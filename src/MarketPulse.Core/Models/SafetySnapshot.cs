namespace MarketPulse.Core.Models;

public sealed record SafetySnapshot(
    bool AllowAutomatedTrading,
    bool AllowUnapprovedYouTubePublish,
    bool AllowLlmGeneratedShellCommands,
    bool ForecastsAreGuaranteed,
    bool RequireHumanApprovalForPublish,
    string PolicySummary);
