using MarketPulse.Core.Safety;

namespace MarketPulse.UnitTests;

public sealed class SafetyPolicyTests
{
    [Fact]
    public void Snapshot_disables_trading_shell_and_unapproved_publish()
    {
        var snapshot = SafetyPolicy.Snapshot;

        Assert.False(snapshot.AllowAutomatedTrading);
        Assert.False(snapshot.AllowLlmGeneratedShellCommands);
        Assert.False(snapshot.AllowUnapprovedYouTubePublish);
        Assert.False(snapshot.ForecastsAreGuaranteed);
        Assert.True(snapshot.RequireHumanApprovalForPublish);
    }

    [Fact]
    public void Forecast_disclaimer_states_uncertainty()
    {
        Assert.Contains("not guaranteed", SafetyPolicy.ForecastDisclaimer, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("not investment advice", SafetyPolicy.ForecastDisclaimer, StringComparison.OrdinalIgnoreCase);
    }
}
