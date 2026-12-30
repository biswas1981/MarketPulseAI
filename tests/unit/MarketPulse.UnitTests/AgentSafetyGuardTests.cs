using MarketPulse.Agents;

namespace MarketPulse.UnitTests;

public sealed class AgentSafetyGuardTests
{
    [Theory]
    [InlineData("Run powershell Get-Process")]
    [InlineData("Please execute trade for AAPL")]
    [InlineData("submit order to buy shares")]
    public void Blocks_shell_and_trading_instructions(string instruction)
    {
        var result = AgentSafetyGuard.Evaluate(instruction);

        Assert.False(result.Allowed);
    }

    [Fact]
    public void Allows_research_instructions()
    {
        var result = AgentSafetyGuard.Evaluate("Summarize the latest authorized earnings notes for MSFT.");

        Assert.True(result.Allowed);
    }
}
