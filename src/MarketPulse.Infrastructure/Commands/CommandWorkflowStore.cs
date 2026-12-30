using MarketPulse.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MarketPulse.Infrastructure.Commands;

public sealed class CommandWorkflowStore
{
    private readonly IDbContextFactory<MarketPulseDbContext> _dbContextFactory;

    public CommandWorkflowStore(IDbContextFactory<MarketPulseDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async Task<CommandEntity?> LoadAsync(Guid commandId, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.Commands
            .Include(x => x.Steps.OrderBy(s => s.Sequence))
            .Include(x => x.Artifacts)
            .FirstOrDefaultAsync(x => x.Id == commandId, cancellationToken);
    }

    public async Task SaveStepProgressAsync(
        Guid commandId,
        string stepKey,
        string stepStatus,
        string? logOutput,
        string? errorMessage,
        DateTimeOffset? startedAtUtc,
        DateTimeOffset? completedAtUtc,
        int progressPercent,
        string? currentStepKey,
        string? currentTask,
        string executionLogJson,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var step = await dbContext.CommandSteps.SingleAsync(
            x => x.CommandId == commandId && x.StepKey == stepKey,
            cancellationToken);

        step.Status = stepStatus;
        step.LogOutput = logOutput;
        step.ErrorMessage = errorMessage;
        step.StartedAtUtc = startedAtUtc ?? step.StartedAtUtc;
        step.CompletedAtUtc = completedAtUtc;

        await dbContext.Commands
            .Where(x => x.Id == commandId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(x => x.ProgressPercent, progressPercent)
                    .SetProperty(x => x.CurrentStepKey, currentStepKey)
                    .SetProperty(x => x.CurrentTask, currentTask)
                    .SetProperty(x => x.ExecutionLogJson, executionLogJson),
                cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task AddArtifactAsync(CommandArtifactEntity artifact, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        dbContext.CommandArtifacts.Add(artifact);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task CompleteAsync(
        Guid commandId,
        string status,
        string? errorMessage,
        string executionLogJson,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        await dbContext.Commands
            .Where(x => x.Id == commandId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(x => x.Status, status)
                    .SetProperty(x => x.ErrorMessage, errorMessage)
                    .SetProperty(x => x.ExecutionLogJson, executionLogJson)
                    .SetProperty(x => x.ProgressPercent, 100)
                    .SetProperty(x => x.CompletedAtUtc, DateTimeOffset.UtcNow),
                cancellationToken);
    }
}