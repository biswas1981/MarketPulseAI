using System.Text.Json;
using MarketPulse.Core.Abstractions;
using MarketPulse.Core.Commands;
using MarketPulse.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MarketPulse.Infrastructure.Commands;

public sealed class CommandService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly MarketPulseDbContext _dbContext;
    private readonly ICommandClassifier _classifier;
    private readonly IExecutionPlanBuilder _planBuilder;
    private readonly IClock _clock;
    private readonly ILogger<CommandService> _logger;

    public CommandService(
        MarketPulseDbContext dbContext,
        ICommandClassifier classifier,
        IExecutionPlanBuilder planBuilder,
        IClock clock,
        ILogger<CommandService> logger)
    {
        _dbContext = dbContext;
        _classifier = classifier;
        _planBuilder = planBuilder;
        _clock = clock;
        _logger = logger;
    }

    public async Task<(CommandDetailDto? Detail, string? Error)> SubmitAsync(
        string rawText,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var classification = _classifier.Classify(rawText);
        if (!classification.IsValid)
        {
            return (null, classification.ValidationError);
        }

        var plan = _planBuilder.BuildPlan(classification);
        var now = _clock.UtcNow;
        var command = new CommandEntity
        {
            Id = Guid.NewGuid(),
            CreatedAtUtc = now,
            RawText = rawText.Trim(),
            PrimaryIntent = classification.PrimaryIntent,
            DetectedIntentsJson = JsonSerializer.Serialize(classification.DetectedIntents, JsonOptions),
            SymbolsJson = JsonSerializer.Serialize(classification.Symbols, JsonOptions),
            RegionsJson = JsonSerializer.Serialize(classification.Regions, JsonOptions),
            ClassificationSummary = classification.Summary,
            RequiresPublishApproval = classification.RequiresPublishApproval,
            RequiresApproval = true,
            Status = CommandStatuses.AwaitingApproval,
            ProgressPercent = 0,
            CorrelationId = correlationId,
            ExecutionLogJson = JsonSerializer.Serialize(new[] { $"[{now:O}] Plan generated with {plan.Count} steps." }, JsonOptions)
        };

        foreach (var step in plan)
        {
            command.Steps.Add(new CommandStepEntity
            {
                Sequence = step.Sequence,
                StepKey = step.StepKey,
                Title = step.Title,
                Description = step.Description,
                Status = CommandStepStatuses.Pending
            });
        }

        _dbContext.Commands.Add(command);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Command {CommandId} submitted with intent {Intent}", command.Id, command.PrimaryIntent);

        return (await MapDetailAsync(command.Id, cancellationToken), null);
    }

    public async Task<CommandDetailDto?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await MapDetailAsync(id, cancellationToken);

    public async Task<IReadOnlyList<CommandSummaryDto>> GetHistoryAsync(int take, CancellationToken cancellationToken)
    {
        take = Math.Clamp(take, 1, 100);
        var items = await _dbContext.Commands
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(take)
            .ToListAsync(cancellationToken);

        return items.Select(MapSummary).ToArray();
    }

    public async Task<(CommandDetailDto? Detail, string? Error)> ApproveAsync(
        Guid id,
        string? approvedBy,
        CancellationToken cancellationToken)
    {
        var command = await _dbContext.Commands.Include(x => x.Steps).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (command is null)
        {
            return (null, "Command not found.");
        }

        if (command.Status is not (CommandStatuses.AwaitingApproval or CommandStatuses.PlanReady))
        {
            return (null, $"Command cannot be approved while status is {command.Status}.");
        }

        command.ApprovedAtUtc = _clock.UtcNow;
        command.ApprovedBy = string.IsNullOrWhiteSpace(approvedBy) ? "dashboard-operator" : approvedBy.Trim();
        command.Status = CommandStatuses.Running;
        command.StartedAtUtc ??= _clock.UtcNow;
        await AppendLogAsync(command, $"Approved by {command.ApprovedBy}. Execution started.");
        await _dbContext.SaveChangesAsync(cancellationToken);
        return (await MapDetailAsync(id, cancellationToken), null);
    }

    public async Task<(CommandDetailDto? Detail, string? Error)> CancelAsync(Guid id, CancellationToken cancellationToken)
    {
        var command = await _dbContext.Commands.Include(x => x.Steps).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (command is null)
        {
            return (null, "Command not found.");
        }

        if (command.Status is CommandStatuses.Completed or CommandStatuses.CompletedWithWarnings or CommandStatuses.Cancelled)
        {
            return (null, $"Command cannot be cancelled while status is {command.Status}.");
        }

        command.CancellationRequested = true;
        command.Status = CommandStatuses.Cancelled;
        command.CompletedAtUtc = _clock.UtcNow;
        foreach (var step in command.Steps.Where(s => s.Status is CommandStepStatuses.Pending or CommandStepStatuses.Running))
        {
            step.Status = CommandStepStatuses.Cancelled;
            step.CompletedAtUtc = _clock.UtcNow;
        }

        await AppendLogAsync(command, "Cancellation requested by operator.");
        await _dbContext.SaveChangesAsync(cancellationToken);
        return (await MapDetailAsync(id, cancellationToken), null);
    }

    public async Task<CommandEntity?> GetTrackedAsync(Guid id, CancellationToken cancellationToken) =>
        await _dbContext.Commands
            .Include(x => x.Steps.OrderBy(s => s.Sequence))
            .Include(x => x.Artifacts)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task SaveAsync(CancellationToken cancellationToken) =>
        await _dbContext.SaveChangesAsync(cancellationToken);

    public async Task AppendLogAsync(CommandEntity command, string message)
    {
        var lines = DeserializeList(command.ExecutionLogJson);
        lines.Add($"[{_clock.UtcNow:O}] {message}");
        command.ExecutionLogJson = JsonSerializer.Serialize(lines, JsonOptions);
        await Task.CompletedTask;
    }

    private async Task<CommandDetailDto?> MapDetailAsync(Guid id, CancellationToken cancellationToken)
    {
        var command = await _dbContext.Commands
            .AsNoTracking()
            .Include(x => x.Steps.OrderBy(s => s.Sequence))
            .Include(x => x.Artifacts.OrderByDescending(a => a.CreatedAtUtc))
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return command is null ? null : MapDetail(command);
    }

    private static CommandSummaryDto MapSummary(CommandEntity command) =>
        new()
        {
            Id = command.Id,
            RawText = command.RawText,
            Status = command.Status,
            PrimaryIntent = command.PrimaryIntent,
            ProgressPercent = command.ProgressPercent,
            CurrentTask = command.CurrentTask,
            CreatedAtUtc = command.CreatedAtUtc,
            CompletedAtUtc = command.CompletedAtUtc
        };

    public CommandDetailDto MapDetail(CommandEntity command)
    {
        var intents = DeserializeList(command.DetectedIntentsJson);
        var symbols = DeserializeList(command.SymbolsJson);
        var regions = DeserializeList(command.RegionsJson);
        var logs = DeserializeList(command.ExecutionLogJson);

        return new CommandDetailDto
        {
            Id = command.Id,
            RawText = command.RawText,
            Status = command.Status,
            ProgressPercent = command.ProgressPercent,
            CurrentTask = command.CurrentTask,
            CurrentStepKey = command.CurrentStepKey,
            Classification = new CommandClassificationDto
            {
                PrimaryIntent = command.PrimaryIntent,
                DetectedIntents = intents,
                Symbols = symbols,
                Regions = regions,
                RequiresPublishApproval = command.RequiresPublishApproval,
                Summary = command.ClassificationSummary
            },
            PlanPreview = command.Steps
                .OrderBy(s => s.Sequence)
                .Select(s => new ExecutionPlanStepDto
                {
                    Sequence = s.Sequence,
                    StepKey = s.StepKey,
                    Title = s.Title,
                    Description = s.Description
                })
                .ToArray(),
            Steps = command.Steps
                .OrderBy(s => s.Sequence)
                .Select(s => new CommandStepDto
                {
                    Sequence = s.Sequence,
                    StepKey = s.StepKey,
                    Title = s.Title,
                    Status = s.Status,
                    LogOutput = s.LogOutput,
                    ErrorMessage = s.ErrorMessage,
                    StartedAtUtc = s.StartedAtUtc,
                    CompletedAtUtc = s.CompletedAtUtc
                })
                .ToArray(),
            Artifacts = command.Artifacts.Select(a => new CommandArtifactDto
            {
                Id = a.Id,
                ArtifactType = a.ArtifactType,
                FileName = a.FileName,
                RelativePath = a.RelativePath,
                ContentType = a.ContentType,
                SizeBytes = a.SizeBytes,
                CreatedAtUtc = a.CreatedAtUtc,
                DownloadUrl = $"/api/commands/{command.Id}/artifacts/{a.Id}/download"
            }).ToArray(),
            ExecutionLog = logs,
            ErrorMessage = command.ErrorMessage,
            RequiresApproval = command.RequiresApproval,
            CanApprove = command.Status is CommandStatuses.AwaitingApproval or CommandStatuses.PlanReady,
            CanCancel = command.Status is CommandStatuses.AwaitingApproval
                or CommandStatuses.PlanReady
                or CommandStatuses.Running,
            CreatedAtUtc = command.CreatedAtUtc,
            ApprovedAtUtc = command.ApprovedAtUtc,
            StartedAtUtc = command.StartedAtUtc,
            CompletedAtUtc = command.CompletedAtUtc
        };
    }

    private static List<string> DeserializeList(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<List<string>>(json, JsonOptions) ?? [];
        }
        catch
        {
            return [];
        }
    }
}