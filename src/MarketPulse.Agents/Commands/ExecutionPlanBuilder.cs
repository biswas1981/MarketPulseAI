using MarketPulse.Core.Commands;

namespace MarketPulse.Agents.Commands;

public sealed class ExecutionPlanBuilder : IExecutionPlanBuilder
{
    private static readonly IReadOnlyList<PlannedStep> FullDailyPlan =
    [
        Step(1, "market_calendar", "Check market calendar", "Confirm trading session, holidays, and earnings windows for the target region."),
        Step(2, "collect_market_data", "Collect authorized market data", "Pull quotes and index levels from configured providers only."),
        Step(3, "validate_data", "Validate collected data", "Verify provenance, timestamps, and completeness. Never fabricate missing prices."),
        Step(4, "collect_news", "Collect financial news", "Gather authorized headlines and filings linked to detected symbols."),
        Step(5, "technical_analysis", "Run technical analysis", "Compute indicators and key levels using validated market data."),
        Step(6, "market_research", "Generate market research", "Produce evidence-based narrative with limitations and sources."),
        Step(7, "forecast_scenarios", "Generate forecast scenarios", "Request model-backed scenarios or document why forecasts are disabled."),
        Step(8, "create_report", "Create report", "Write the market report artifact to storage."),
        Step(9, "video_script", "Generate video script", "Draft narration script aligned with the report."),
        Step(10, "voiceover", "Generate voice-over", "Prepare voice-over job specification or audio placeholder manifest."),
        Step(11, "render_video", "Render video", "Invoke FFmpeg pipeline when configured."),
        Step(12, "quality_checks", "Run quality checks", "Validate script length, disclaimers, and safety policy markers."),
        Step(13, "youtube_metadata", "Prepare YouTube metadata", "Generate title, description, tags, and thumbnail brief."),
        Step(14, "await_publish_approval", "Await publish approval", "Hold publishing until explicit human approval is recorded.")
    ];

    public IReadOnlyList<PlannedStep> BuildPlan(CommandClassificationResult classification)
    {
        if (classification.DetectedIntents.Contains(CommandIntents.DailyWorkflow))
        {
            return FullDailyPlan;
        }

        var steps = new List<PlannedStep>();
        var seq = 1;

        void Add(string key, string title, string description)
        {
            steps.Add(Step(seq++, key, title, description));
        }

        var intents = classification.DetectedIntents.ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (intents.Contains(CommandIntents.MarketAnalysis)
            || intents.Contains(CommandIntents.IndexAnalysis)
            || intents.Contains(CommandIntents.SectorScan)
            || intents.Contains(CommandIntents.PrepareAnalysis))
        {
            Add("market_calendar", "Check market calendar", "Confirm session context for the analysis request.");
            Add("collect_market_data", "Collect authorized market data", "Pull index and symbol data for detected tickers.");
            Add("validate_data", "Validate collected data", "Verify data provenance and reject invented prices.");
        }

        if (intents.Contains(CommandIntents.SectorScan))
        {
            Add("sector_scan", "Scan sector strength", "Rank sectors by relative strength using available market data.");
        }

        if (intents.Contains(CommandIntents.MarketAnalysis)
            || intents.Contains(CommandIntents.IndexAnalysis))
        {
            Add("technical_analysis", "Run technical analysis", "Summarize trend, momentum, and volatility context.");
            Add("market_research", "Generate market research", "Produce structured findings for the command.");
        }

        if (intents.Contains(CommandIntents.PredictionReview))
        {
            Add("prediction_review", "Compare predictions vs actuals", "Match stored forecasts with realized outcomes when data exists.");
        }

        if (intents.Contains(CommandIntents.GenerateReport) || intents.Contains(CommandIntents.MarketAnalysis))
        {
            if (!steps.Any(s => s.StepKey == "create_report"))
            {
                Add("forecast_scenarios", "Generate forecast scenarios", "Document forecast availability and uncertainty.");
                Add("create_report", "Create report", "Persist report artifact under storage/reports.");
            }
        }

        if (intents.Contains(CommandIntents.CreatePresentation))
        {
            Add("create_presentation", "Create PowerPoint presentation", "Build presentation outline and slide manifest.");
        }

        if (intents.Contains(CommandIntents.CreateVideo) || intents.Contains(CommandIntents.PrepareAnalysis))
        {
            Add("video_script", "Generate video script", "Draft video narration from research output.");
            Add("voiceover", "Generate voice-over", "Prepare audio generation manifest.");
            Add("render_video", "Render video", "Render video when FFmpeg and media assets are configured.");
            Add("quality_checks", "Run quality checks", "Validate compliance and duration targets.");
            Add("youtube_metadata", "Prepare YouTube metadata", "Prepare upload metadata without auto-publishing.");
            Add("await_publish_approval", "Await publish approval", "Block publish until approved in the dashboard.");
        }

        if (intents.Contains(CommandIntents.CreateShorts))
        {
            Add("shorts_scripts", "Create YouTube Shorts scripts", "Generate three short-form scripts from research.");
            Add("youtube_metadata", "Prepare YouTube metadata", "Prepare shorts metadata bundles.");
            Add("await_publish_approval", "Await publish approval", "Hold shorts upload until explicitly approved.");
        }

        if (steps.Count == 0)
        {
            return
            [
                Step(1, "market_research", "Generate market research", "Produce a bounded research summary for the command."),
                Step(2, "create_report", "Create report", "Persist report artifact for operator review.")
            ];
        }

        return Deduplicate(steps);
    }

    private static IReadOnlyList<PlannedStep> Deduplicate(List<PlannedStep> steps)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<PlannedStep>();
        var seq = 1;
        foreach (var step in steps)
        {
            if (!seen.Add(step.StepKey))
            {
                continue;
            }

            result.Add(Step(seq++, step.StepKey, step.Title, step.Description));
        }

        return result;
    }

    private static PlannedStep Step(int sequence, string key, string title, string description) =>
        new()
        {
            Sequence = sequence,
            StepKey = key,
            Title = title,
            Description = description
        };
}