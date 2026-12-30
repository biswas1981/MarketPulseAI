using MarketPulse.Core.Models;

namespace MarketPulse.Core.Safety;

public static class SafetyPolicy
{
    public const string ForecastDisclaimer =
        "MarketPulse AI produces research scenarios with uncertainty, evidence and limitations. Forecasts are not guaranteed and are not investment advice. No automated trading is permitted.";

    public static SafetySnapshot Snapshot { get; } = new(
        AllowAutomatedTrading: false,
        AllowUnapprovedYouTubePublish: false,
        AllowLlmGeneratedShellCommands: false,
        ForecastsAreGuaranteed: false,
        RequireHumanApprovalForPublish: true,
        PolicySummary: "Human approval is required before YouTube publication. Agents cannot trade, cannot run arbitrary shell commands, and cannot change production model parameters without validation.");

    public static void EnsureTradingDisabled()
    {
        if (Snapshot.AllowAutomatedTrading)
        {
            throw new InvalidOperationException("Automated trading must remain disabled.");
        }
    }
}
