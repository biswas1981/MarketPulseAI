using MarketPulse.Core.Abstractions;
using MarketPulse.Core.Models;
using MarketPulse.Core.Safety;

namespace MarketPulse.Agents;

public sealed class AgentsHealthCheck : IModuleHealthCheck
{
    private readonly IClock _clock;

    public AgentsHealthCheck(IClock clock)
    {
        _clock = clock;
    }

    public string ModuleName => "MarketPulse.Agents";

    public Task<ModuleHealth> CheckAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        SafetyPolicy.EnsureTradingDisabled();

        return Task.FromResult(new ModuleHealth(
            ModuleName,
            HealthState.Healthy,
            "Agent safety guard is active. Shell execution and automated trading are blocked.",
            _clock.UtcNow,
            new Dictionary<string, string>
            {
                ["allowAutomatedTrading"] = SafetyPolicy.Snapshot.AllowAutomatedTrading.ToString(),
                ["allowLlmGeneratedShellCommands"] = SafetyPolicy.Snapshot.AllowLlmGeneratedShellCommands.ToString()
            }));
    }
}
