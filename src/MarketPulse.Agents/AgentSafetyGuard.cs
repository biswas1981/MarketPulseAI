using MarketPulse.Core.Safety;

namespace MarketPulse.Agents;

public static class AgentSafetyGuard
{
    private static readonly string[] BlockedTokens =
    [
        "cmd.exe",
        "powershell",
        "pwsh",
        "/bin/sh",
        "bash -c",
        "invoke-expression",
        "start-process",
        "place order",
        "submit order",
        "market order",
        "limit order",
        "buy shares",
        "sell shares",
        "execute trade",
        "auto trade",
        "automated trading"
    ];

    public static GuardedOperationResult Evaluate(string? instruction)
    {
        SafetyPolicy.EnsureTradingDisabled();

        if (string.IsNullOrWhiteSpace(instruction))
        {
            return GuardedOperationResult.Deny("Agent instructions cannot be empty.");
        }

        var normalized = instruction.Trim().ToLowerInvariant();
        foreach (var token in BlockedTokens)
        {
            if (normalized.Contains(token, StringComparison.Ordinal))
            {
                return GuardedOperationResult.Deny(
                    $"Instruction blocked by safety policy because it matched '{token}'. Agents cannot run shell commands or trade.");
            }
        }

        return GuardedOperationResult.Allow("Instruction passed the agent safety guard.");
    }
}
