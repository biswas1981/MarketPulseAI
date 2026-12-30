using System.Text.RegularExpressions;
using MarketPulse.Core.Commands;

namespace MarketPulse.Agents.Commands;

public sealed class CommandClassifier : ICommandClassifier
{
    private static readonly string[] IndianMarkers =
    [
        "indian", "india", "nifty", "bank nifty", "banknifty", "sensex", "nse", "bse"
    ];

    public CommandClassificationResult Classify(string rawText)
    {
        var text = rawText?.Trim() ?? string.Empty;
        if (text.Length < 3)
        {
            return Invalid(text, "Command must be at least 3 characters.");
        }

        if (text.Length > 4000)
        {
            return Invalid(text, "Command must be 4000 characters or fewer.");
        }

        var lower = text.ToLowerInvariant();
        var intents = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var symbols = new List<string>();
        var regions = new List<string>();

        if (IndianMarkers.Any(marker => lower.Contains(marker, StringComparison.Ordinal)))
        {
            regions.Add("India");
        }

        if (Regex.IsMatch(lower, @"\bnifty\s*50\b") || lower.Contains("nifty 50"))
        {
            symbols.Add("NIFTY50");
            intents.Add(CommandIntents.IndexAnalysis);
        }

        if (lower.Contains("bank nifty") || lower.Contains("banknifty"))
        {
            symbols.Add("BANKNIFTY");
            intents.Add(CommandIntents.IndexAnalysis);
        }

        if (lower.Contains("sector"))
        {
            intents.Add(CommandIntents.SectorScan);
        }

        if (lower.Contains("report"))
        {
            intents.Add(CommandIntents.GenerateReport);
        }

        if (lower.Contains("powerpoint") || lower.Contains("presentation") || lower.Contains("deck"))
        {
            intents.Add(CommandIntents.CreatePresentation);
        }

        if (lower.Contains("short") && (lower.Contains("youtube") || lower.Contains("shorts")))
        {
            intents.Add(CommandIntents.CreateShorts);
        }
        else if (lower.Contains("youtube") || lower.Contains("video"))
        {
            intents.Add(CommandIntents.CreateVideo);
        }

        if (lower.Contains("prediction") && (lower.Contains("compare") || lower.Contains("actual") || lower.Contains("yesterday")))
        {
            intents.Add(CommandIntents.PredictionReview);
        }

        if (lower.Contains("tomorrow") && (lower.Contains("analysis") || lower.Contains("video") || lower.Contains("prepare")))
        {
            intents.Add(CommandIntents.PrepareAnalysis);
        }

        if (lower.Contains("daily workflow") || lower.Contains("complete daily") || lower.Contains("run the complete"))
        {
            intents.Add(CommandIntents.DailyWorkflow);
        }

        if (lower.Contains("analyze") || lower.Contains("analyse") || lower.Contains("market"))
        {
            intents.Add(CommandIntents.MarketAnalysis);
        }

        if (intents.Count == 0)
        {
            intents.Add(CommandIntents.GeneralResearch);
        }

        if (intents.Contains(CommandIntents.DailyWorkflow))
        {
            intents.Add(CommandIntents.MarketAnalysis);
            intents.Add(CommandIntents.GenerateReport);
            intents.Add(CommandIntents.CreateVideo);
        }

        var primary = SelectPrimary(intents);
        var requiresPublish = intents.Contains(CommandIntents.CreateVideo)
            || intents.Contains(CommandIntents.CreateShorts)
            || lower.Contains("publish");

        var summary =
            $"Detected {intents.Count} intent(s): {string.Join(", ", intents)}. " +
            $"Region: {(regions.Count > 0 ? string.Join(", ", regions) : "unspecified")}. " +
            $"Symbols: {(symbols.Count > 0 ? string.Join(", ", symbols) : "none extracted")}.";

        return new CommandClassificationResult
        {
            PrimaryIntent = primary,
            DetectedIntents = intents.OrderBy(x => x).ToArray(),
            Symbols = symbols,
            Regions = regions,
            RequiresPublishApproval = requiresPublish,
            Summary = summary,
            IsValid = true
        };
    }

    private static string SelectPrimary(HashSet<string> intents)
    {
        if (intents.Contains(CommandIntents.DailyWorkflow))
        {
            return CommandIntents.DailyWorkflow;
        }

        foreach (var candidate in new[]
                 {
                     CommandIntents.PredictionReview,
                     CommandIntents.CreateShorts,
                     CommandIntents.CreateVideo,
                     CommandIntents.CreatePresentation,
                     CommandIntents.GenerateReport,
                     CommandIntents.SectorScan,
                     CommandIntents.IndexAnalysis,
                     CommandIntents.PrepareAnalysis,
                     CommandIntents.MarketAnalysis,
                     CommandIntents.GeneralResearch
                 })
        {
            if (intents.Contains(candidate))
            {
                return candidate;
            }
        }

        return CommandIntents.GeneralResearch;
    }

    private static CommandClassificationResult Invalid(string text, string error) =>
        new()
        {
            PrimaryIntent = CommandIntents.GeneralResearch,
            DetectedIntents = [],
            Symbols = [],
            Regions = [],
            RequiresPublishApproval = false,
            Summary = string.IsNullOrWhiteSpace(text) ? "Empty command" : text,
            IsValid = false,
            ValidationError = error
        };
}