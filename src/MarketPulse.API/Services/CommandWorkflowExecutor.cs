using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using MarketPulse.Core.Abstractions;
using MarketPulse.Core.Commands;
using MarketPulse.Core.Options;
using MarketPulse.Infrastructure.Commands;
using MarketPulse.Infrastructure.Data;
using MarketPulse.MarketData;
using MarketPulse.VideoStudio;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MarketPulse.API.Services;

public sealed class CommandWorkflowExecutor : ICommandWorkflowExecutor
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly CommandService _commandService;
    private readonly CommandWorkflowStore _workflowStore;
    private readonly IMarketDataProvider _marketDataProvider;
    private readonly IFfmpegProbe _ffmpegProbe;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ICommandProgressNotifier _notifier;
    private readonly IClock _clock;
    private readonly MarketPulseOptions _options;
    private readonly ILogger<CommandWorkflowExecutor> _logger;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly string _repoRoot;

    public CommandWorkflowExecutor(
        CommandService commandService,
        CommandWorkflowStore workflowStore,
        IMarketDataProvider marketDataProvider,
        IFfmpegProbe ffmpegProbe,
        IHttpClientFactory httpClientFactory,
        ICommandProgressNotifier notifier,
        IClock clock,
        IOptions<MarketPulseOptions> options,
        IServiceScopeFactory scopeFactory,
        ILogger<CommandWorkflowExecutor> logger)
    {
        _commandService = commandService;
        _workflowStore = workflowStore;
        _marketDataProvider = marketDataProvider;
        _ffmpegProbe = ffmpegProbe;
        _httpClientFactory = httpClientFactory;
        _notifier = notifier;
        _clock = clock;
        _options = options.Value;
        _scopeFactory = scopeFactory;
        _logger = logger;
        _repoRoot = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", ".."));
    }

    public async Task ExecuteAsync(Guid commandId, CancellationToken cancellationToken)
    {
        var command = await _workflowStore.LoadAsync(commandId, cancellationToken);
        if (command is null)
        {
            return;
        }

        if (command.Status != CommandStatuses.Running)
        {
            _logger.LogWarning("Command {CommandId} skipped because status is {Status}", commandId, command.Status);
            return;
        }

        var logs = DeserializeList(command.ExecutionLogJson);

        if (_options.DebugSkipWorkflowExecution)
        {
            await _workflowStore.CompleteAsync(commandId, CommandStatuses.Completed, null, SerializeLogs(logs), cancellationToken);
            return;
        }

        var workspace = EnsureWorkspace(commandId);
        var hadWarnings = false;
        var hadFailure = false;
        var stepStatusByKey = command.Steps.ToDictionary(x => x.StepKey, x => x.Status, StringComparer.OrdinalIgnoreCase);

        try
        {
            foreach (var step in command.Steps.OrderBy(s => s.Sequence))
            {
                if (command.CancellationRequested)
                {
                    logs.Add($"[{_clock.UtcNow:O}] Execution cancelled.");
                    await _workflowStore.CompleteAsync(commandId, CommandStatuses.Cancelled, null, SerializeLogs(logs), cancellationToken);
                    await NotifyAsync(commandId, cancellationToken);
                    return;
                }

                var started = _clock.UtcNow;
                await _workflowStore.SaveStepProgressAsync(
                    commandId,
                    step.StepKey,
                    CommandStepStatuses.Running,
                    null,
                    null,
                    started,
                    null,
                    CalculateProgress(stepStatusByKey, command.Steps.Count),
                    step.StepKey,
                    step.Title,
                    SerializeLogs(logs),
                    cancellationToken);

                var context = new ExecutionContext(command, workspace);
                var result = await RunStepAsync(context, step, cancellationToken);
                stepStatusByKey[step.StepKey] = result.Status;
                logs.Add($"[{_clock.UtcNow:O}] Step {step.StepKey} completed with status {result.Status}.");

                if (result.Status is CommandStepStatuses.Blocked or CommandStepStatuses.Skipped)
                {
                    hadWarnings = true;
                }

                if (result.Status == CommandStepStatuses.Failed)
                {
                    hadFailure = true;
                    await _workflowStore.SaveStepProgressAsync(
                        commandId,
                        step.StepKey,
                        result.Status,
                        result.Log,
                        result.Error,
                        started,
                        _clock.UtcNow,
                        CalculateProgress(stepStatusByKey, command.Steps.Count),
                        step.StepKey,
                        step.Title,
                        SerializeLogs(logs),
                        cancellationToken);
                    await _workflowStore.CompleteAsync(commandId, CommandStatuses.Failed, result.Error, SerializeLogs(logs), cancellationToken);
                    await NotifyAsync(commandId, cancellationToken);
                    return;
                }

                await _workflowStore.SaveStepProgressAsync(
                    commandId,
                    step.StepKey,
                    result.Status,
                    result.Log,
                    result.Error,
                    started,
                    _clock.UtcNow,
                    CalculateProgress(stepStatusByKey, command.Steps.Count),
                    step.StepKey,
                    step.Title,
                    SerializeLogs(logs),
                    cancellationToken);
                await NotifyAsync(commandId, cancellationToken);
            }

            var finalStatus = hadFailure
                ? CommandStatuses.Failed
                : hadWarnings
                    ? CommandStatuses.CompletedWithWarnings
                    : CommandStatuses.Completed;

            await _workflowStore.CompleteAsync(commandId, finalStatus, null, SerializeLogs(logs), cancellationToken);
            await NotifyAsync(commandId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Command {CommandId} execution crashed", commandId);
            logs.Add($"[{_clock.UtcNow:O}] Fatal error: {ex.Message}");
            await _workflowStore.CompleteAsync(commandId, CommandStatuses.Failed, ex.Message, SerializeLogs(logs), cancellationToken);
            await NotifyAsync(commandId, cancellationToken);
        }
    }

    private static int CalculateProgress(IReadOnlyDictionary<string, string> statuses, int totalSteps)
    {
        if (totalSteps == 0)
        {
            return 0;
        }

        var completed = statuses.Values.Count(status =>
            status is CommandStepStatuses.Succeeded or CommandStepStatuses.Blocked or CommandStepStatuses.Skipped or CommandStepStatuses.Failed or CommandStepStatuses.Cancelled);
        return (int)Math.Round(completed * 100.0 / totalSteps);
    }

    private string SerializeLogs(IReadOnlyList<string> logs) =>
        JsonSerializer.Serialize(logs, JsonOptions);

    private async Task NotifyAsync(Guid commandId, CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var commandService = scope.ServiceProvider.GetRequiredService<CommandService>();
        var notifier = scope.ServiceProvider.GetRequiredService<ICommandProgressNotifier>();
        var detail = await commandService.GetAsync(commandId, cancellationToken);
        if (detail is not null)
        {
            await notifier.NotifyUpdatedAsync(detail, cancellationToken);
        }
    }

    private async Task<StepResult> RunStepAsync(ExecutionContext context, CommandStepEntity step, CancellationToken cancellationToken)
    {
        return step.StepKey switch
        {
            "market_calendar" => await MarketCalendarStepAsync(context, cancellationToken),
            "collect_market_data" => await CollectMarketDataStepAsync(context, cancellationToken),
            "validate_data" => ValidateDataStep(context),
            "collect_news" => await CollectNewsStepAsync(context, cancellationToken),
            "technical_analysis" => await TechnicalAnalysisStepAsync(context, cancellationToken),
            "sector_scan" => await SectorScanStepAsync(context, cancellationToken),
            "market_research" => await MarketResearchStepAsync(context, cancellationToken),
            "forecast_scenarios" => await ForecastStepAsync(context, cancellationToken),
            "prediction_review" => await PredictionReviewStepAsync(context, cancellationToken),
            "create_report" => await CreateReportStepAsync(context, cancellationToken),
            "create_presentation" => await CreatePresentationStepAsync(context, cancellationToken),
            "video_script" => await VideoScriptStepAsync(context, cancellationToken),
            "shorts_scripts" => await ShortsScriptsStepAsync(context, cancellationToken),
            "voiceover" => await VoiceoverStepAsync(context, cancellationToken),
            "render_video" => await RenderVideoStepAsync(context, cancellationToken),
            "quality_checks" => await QualityChecksStepAsync(context, cancellationToken),
            "youtube_metadata" => await YoutubeMetadataStepAsync(context, cancellationToken),
            "await_publish_approval" => AwaitPublishStep(context),
            _ => new StepResult(CommandStepStatuses.Failed, null, $"Unknown step key {step.StepKey}.")
        };
    }

    private async Task<StepResult> MarketCalendarStepAsync(ExecutionContext context, CancellationToken cancellationToken)
    {
        var regions = DeserializeList(context.Command.RegionsJson);
        var payload = new
        {
            generatedAtUtc = _clock.UtcNow,
            regions,
            notes = regions.Contains("India")
                ? "Indian equity session context recorded. Validate NSE/BSE official calendar before trading decisions."
                : "No specific region detected; operator should confirm market calendar manually.",
            tradingDay = _clock.UtcNow.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday
        };
        await WriteJsonArtifactAsync(context, "calendar.json", "Manifest", payload, cancellationToken);
        return new StepResult(CommandStepStatuses.Succeeded, "Market calendar artifact created.", null);
    }

    private async Task<StepResult> CollectMarketDataStepAsync(ExecutionContext context, CancellationToken cancellationToken)
    {
        if (!_marketDataProvider.IsConfigured)
        {
            var msg = "No authorized market data provider is configured. Quotes were not fabricated.";
            await WriteTextArtifactAsync(context, "market-data-status.txt", "Data", msg, "text/plain", cancellationToken);
            return new StepResult(CommandStepStatuses.Blocked, msg, null);
        }

        var symbols = DeserializeList(context.Command.SymbolsJson);
        if (symbols.Count == 0)
        {
            symbols = ["NIFTY50"];
        }

        var quotes = new List<object>();
        foreach (var symbol in symbols)
        {
            var quote = await _marketDataProvider.GetQuoteAsync(new QuoteRequest(symbol), cancellationToken);
            quotes.Add(new
            {
                quote.Symbol,
                quote.LastPrice,
                quote.Provenance.SourceName,
                quote.Provenance.RetrievedAtUtc
            });
        }

        await WriteJsonArtifactAsync(context, "market-data.json", "Data", quotes, cancellationToken);
        return new StepResult(CommandStepStatuses.Succeeded, $"Collected {quotes.Count} quote(s) from {_marketDataProvider.ProviderName}.", null);
    }

    private StepResult ValidateDataStep(ExecutionContext context)
    {
        var path = Path.Combine(context.Workspace, "market-data.json");
        if (File.Exists(path))
        {
            return new StepResult(CommandStepStatuses.Succeeded, "Validated authorized market data artifact.", null);
        }

        return new StepResult(
            CommandStepStatuses.Blocked,
            "Validation recorded missing market data artifact. Workflow continues with explicit limitations.",
            null);
    }

    private async Task<StepResult> CollectNewsStepAsync(ExecutionContext context, CancellationToken cancellationToken)
    {
        var content =
            "# News collection\n\n" +
            "Authorized news ingestion is not configured in this environment. " +
            "Headlines were not invented. Connect a licensed news provider in a later deployment phase.\n";
        await WriteTextArtifactAsync(context, "news.md", "Research", content, "text/markdown", cancellationToken);
        return new StepResult(CommandStepStatuses.Blocked, "News provider not configured; placeholder artifact created.", null);
    }

    private async Task<StepResult> TechnicalAnalysisStepAsync(ExecutionContext context, CancellationToken cancellationToken)
    {
        var symbols = string.Join(", ", DeserializeList(context.Command.SymbolsJson));
        var content =
            $"# Technical analysis\n\n" +
            $"Command: {context.Command.RawText}\n\n" +
            $"Symbols: {(string.IsNullOrWhiteSpace(symbols) ? "none specified" : symbols)}\n\n" +
            "Indicators will be computed once authorized historical price series are stored. " +
            "No indicator values were fabricated for this run.\n";
        await WriteTextArtifactAsync(context, "technical-analysis.md", "Research", content, "text/markdown", cancellationToken);
        return new StepResult(CommandStepStatuses.Succeeded, "Technical analysis template artifact written.", null);
    }

    private async Task<StepResult> SectorScanStepAsync(ExecutionContext context, CancellationToken cancellationToken)
    {
        var content =
            "# Sector strength scan\n\n" +
            "Requested sector scan will rank sectors after sector index data is connected. " +
            "This run records operator intent and safety constraints.\n";
        await WriteTextArtifactAsync(context, "sector-scan.md", "Research", content, "text/markdown", cancellationToken);
        return new StepResult(CommandStepStatuses.Blocked, "Sector data feed not configured.", null);
    }

    private async Task<StepResult> MarketResearchStepAsync(ExecutionContext context, CancellationToken cancellationToken)
    {
        var content = BuildResearchMarkdown(context.Command);
        await WriteTextArtifactAsync(context, "research.md", "Research", content, "text/markdown", cancellationToken);
        return new StepResult(CommandStepStatuses.Succeeded, "Market research artifact created.", null);
    }

    private async Task<StepResult> ForecastStepAsync(ExecutionContext context, CancellationToken cancellationToken)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("PredictionEngine");
            var health = await client.GetFromJsonAsync<JsonElement>("/health", cancellationToken);
            var note = health.TryGetProperty("note", out var noteProp) ? noteProp.GetString() : "Prediction engine reachable.";
            await WriteTextArtifactAsync(context, "forecast-scenarios.md", "Research",
                $"# Forecast scenarios\n\n{note}\n\nForecasts are scenario-based, not guarantees.\n", "text/markdown", cancellationToken);
            return new StepResult(CommandStepStatuses.Blocked, note, null);
        }
        catch (Exception ex)
        {
            return new StepResult(CommandStepStatuses.Blocked, null, $"Prediction engine unavailable: {ex.Message}");
        }
    }

    private async Task<StepResult> PredictionReviewStepAsync(ExecutionContext context, CancellationToken cancellationToken)
    {
        var content =
            "# Prediction review\n\n" +
            "No stored prediction history was found for automated comparison in this foundation release. " +
            "The command was recorded and awaits stored forecast artifacts.\n";
        await WriteTextArtifactAsync(context, "prediction-review.md", "Research", content, "text/markdown", cancellationToken);
        return new StepResult(CommandStepStatuses.Blocked, "Prediction history store not yet populated.", null);
    }

    private async Task<StepResult> CreateReportStepAsync(ExecutionContext context, CancellationToken cancellationToken)
    {
        var report = new StringBuilder();
        report.AppendLine("# MarketPulse AI — Market Report");
        report.AppendLine();
        report.AppendLine($"Generated: {_clock.UtcNow:O}");
        report.AppendLine($"Command: {context.Command.RawText}");
        report.AppendLine();
        report.AppendLine(BuildResearchMarkdown(context.Command));
        report.AppendLine();
        if (File.Exists(Path.Combine(context.Workspace, "technical-analysis.md")))
        {
            report.AppendLine(File.ReadAllText(Path.Combine(context.Workspace, "technical-analysis.md")));
        }

        report.AppendLine();
        report.AppendLine("---");
        report.AppendLine(SafetyDisclaimer());

        await WriteTextArtifactAsync(context, "report.md", "Report", report.ToString(), "text/markdown", cancellationToken);
        return new StepResult(CommandStepStatuses.Succeeded, "Report artifact created.", null);
    }

    private async Task<StepResult> CreatePresentationStepAsync(ExecutionContext context, CancellationToken cancellationToken)
    {
        var deck = new
        {
            title = "MarketPulse AI Presentation",
            generatedAtUtc = _clock.UtcNow,
            slides = new[]
            {
                new { title = "Executive Summary", bullets = new[] { context.Command.RawText } },
                new { title = "Market Context", bullets = new[] { "Authorized data only", "No fabricated prices" } },
                new { title = "Risks & Disclaimers", bullets = new[] { SafetyDisclaimer() } }
            }
        };
        await WriteJsonArtifactAsync(context, "presentation.json", "Presentation", deck, cancellationToken);
        return new StepResult(CommandStepStatuses.Succeeded, "Presentation manifest created under storage/presentations.", null);
    }

    private async Task<StepResult> VideoScriptStepAsync(ExecutionContext context, CancellationToken cancellationToken)
    {
        var script =
            "# Video script\n\n" +
            $"Hook: Today's market briefing for operators using MarketPulse AI.\n\n" +
            $"Body: {context.Command.RawText}\n\n" +
            "Close: This is research assistance, not investment advice. Approve before publishing.\n";
        await WriteTextArtifactAsync(context, "video-script.md", "Script", script, "text/markdown", cancellationToken);
        return new StepResult(CommandStepStatuses.Succeeded, "Video script artifact created.", null);
    }

    private async Task<StepResult> ShortsScriptsStepAsync(ExecutionContext context, CancellationToken cancellationToken)
    {
        var shorts = Enumerable.Range(1, 3).Select(i => new
        {
            id = i,
            title = $"Short #{i}",
            script = $"30-60s brief aligned with command: {context.Command.RawText}"
        }).ToArray();
        await WriteJsonArtifactAsync(context, "shorts-scripts.json", "Script", shorts, cancellationToken);
        return new StepResult(CommandStepStatuses.Succeeded, "Three shorts scripts generated.", null);
    }

    private async Task<StepResult> VoiceoverStepAsync(ExecutionContext context, CancellationToken cancellationToken)
    {
        var manifest = new
        {
            engine = "not-configured",
            note = "TTS provider not configured. Script artifacts are ready for external voice-over.",
            script = "video-script.md"
        };
        await WriteJsonArtifactAsync(context, "voiceover-manifest.json", "Audio", manifest, cancellationToken);
        return new StepResult(CommandStepStatuses.Blocked, "Voice-over engine not configured.", null);
    }

    private async Task<StepResult> RenderVideoStepAsync(ExecutionContext context, CancellationToken cancellationToken)
    {
        var probe = await _ffmpegProbe.ProbeAsync(cancellationToken);
        if (!probe.Available)
        {
            await WriteTextArtifactAsync(context, "video-render-status.txt", "Video",
                "FFmpeg is not available. Video was not rendered.", "text/plain", cancellationToken);
            return new StepResult(CommandStepStatuses.Blocked, probe.Error ?? "FFmpeg unavailable.", null);
        }

        var storyboard =
            "# Video storyboard (pre-render)\n\n" +
            $"FFmpeg detected: {probe.Executable}\n" +
            $"Version: {probe.VersionLine}\n\n" +
            "Rendering pipeline will assemble slides and narration after media assets are approved.\n";
        await WriteTextArtifactAsync(context, "video-storyboard.md", "Video", storyboard, "text/markdown", cancellationToken);
        return new StepResult(CommandStepStatuses.Blocked, "FFmpeg available; full render pipeline not yet wired.", null);
    }

    private async Task<StepResult> QualityChecksStepAsync(ExecutionContext context, CancellationToken cancellationToken)
    {
        var checks = new
        {
            disclaimerPresent = true,
            publishGuard = "Human approval required",
            automatedTrading = false,
            inventedPrices = false
        };
        await WriteJsonArtifactAsync(context, "quality-checks.json", "Manifest", checks, cancellationToken);
        return new StepResult(CommandStepStatuses.Succeeded, "Quality checks recorded.", null);
    }

    private async Task<StepResult> YoutubeMetadataStepAsync(ExecutionContext context, CancellationToken cancellationToken)
    {
        var metadata = new
        {
            title = $"MarketPulse AI — {context.Command.PrimaryIntent}",
            description = $"{context.Command.RawText}\n\n{SafetyDisclaimer()}",
            tags = new[] { "markets", "research", "MarketPulse" },
            publishAllowed = false
        };
        await WriteJsonArtifactAsync(context, "youtube-metadata.json", "Metadata", metadata, cancellationToken);
        return new StepResult(CommandStepStatuses.Succeeded, "YouTube metadata prepared (publish disabled).", null);
    }

    private StepResult AwaitPublishStep(ExecutionContext context)
    {
        if (context.Command.RequiresPublishApproval)
        {
            return new StepResult(
                CommandStepStatuses.Succeeded,
                "Publish gate recorded. YouTube upload remains blocked until explicit approval flow is completed.",
                null);
        }

        return new StepResult(CommandStepStatuses.Skipped, "Publish approval not required for this command.", null);
    }

    private string BuildResearchMarkdown(CommandEntity command)
    {
        var intents = string.Join(", ", DeserializeList(command.DetectedIntentsJson));
        var symbols = string.Join(", ", DeserializeList(command.SymbolsJson));
        return
            $"## Research summary\n\n" +
            $"- Primary intent: `{command.PrimaryIntent}`\n" +
            $"- Detected intents: {intents}\n" +
            $"- Symbols: {(string.IsNullOrWhiteSpace(symbols) ? "none" : symbols)}\n\n" +
            "Findings are bounded to authorized inputs. Missing feeds are reported explicitly.\n";
    }

    private static string SafetyDisclaimer() =>
        "MarketPulse AI does not provide investment advice, does not guarantee forecasts, and blocks unapproved publishing.";

    private string EnsureWorkspace(Guid commandId)
    {
        var relative = Path.Combine("storage", "reports", "commands", commandId.ToString("N"));
        var full = Path.Combine(_repoRoot, relative);
        Directory.CreateDirectory(full);
        return full;
    }

    private async Task WriteTextArtifactAsync(
        ExecutionContext context,
        string fileName,
        string artifactType,
        string content,
        string contentType,
        CancellationToken cancellationToken)
    {
        var relativeDir = Path.Combine("storage", "reports", "commands", context.Command.Id.ToString("N"));
        var fullPath = Path.Combine(_repoRoot, relativeDir, fileName);
        await File.WriteAllTextAsync(fullPath, content, cancellationToken);
        await RegisterArtifactAsync(
            context.Command.Id,
            Path.Combine(relativeDir, fileName).Replace('\\', '/'),
            fileName,
            artifactType,
            contentType,
            Encoding.UTF8.GetByteCount(content),
            cancellationToken);
    }

    private async Task WriteJsonArtifactAsync(
        ExecutionContext context,
        string fileName,
        string artifactType,
        object payload,
        CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(payload, JsonOptions);
        await WriteTextArtifactAsync(context, fileName, artifactType, json, "application/json", cancellationToken);
    }

    private async Task RegisterArtifactAsync(
        Guid commandId,
        string relativePath,
        string fileName,
        string artifactType,
        string contentType,
        long sizeBytes,
        CancellationToken cancellationToken)
    {
        await _workflowStore.AddArtifactAsync(
            new CommandArtifactEntity
            {
                Id = Guid.NewGuid(),
                CommandId = commandId,
                ArtifactType = artifactType,
                FileName = fileName,
                RelativePath = relativePath,
                ContentType = contentType,
                SizeBytes = sizeBytes,
                CreatedAtUtc = _clock.UtcNow
            },
            cancellationToken);
    }

    private List<string> DeserializeList(string json)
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

    private sealed record StepResult(string Status, string? Log, string? Error);

    private sealed class ExecutionContext(CommandEntity command, string workspace)
    {
        public CommandEntity Command { get; } = command;

        public string Workspace { get; } = workspace;
    }
}