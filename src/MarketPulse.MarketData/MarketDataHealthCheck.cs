using MarketPulse.Core.Abstractions;
using MarketPulse.Core.Models;

namespace MarketPulse.MarketData;

public sealed class MarketDataHealthCheck : IModuleHealthCheck
{
    private readonly IMarketDataProvider _provider;
    private readonly IClock _clock;

    public MarketDataHealthCheck(IMarketDataProvider provider, IClock clock)
    {
        _provider = provider;
        _clock = clock;
    }

    public string ModuleName => "MarketPulse.MarketData";

    public Task<ModuleHealth> CheckAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var health = _provider.IsConfigured
            ? new ModuleHealth(
                ModuleName,
                HealthState.Degraded,
                $"Market data provider '{_provider.ProviderName}' has credentials, but the live adapter is scheduled for a later prompt.",
                _clock.UtcNow,
                new Dictionary<string, string> { ["provider"] = _provider.ProviderName })
            : new ModuleHealth(
                ModuleName,
                HealthState.NotConfigured,
                "No authorized market data provider is configured. Quotes and history will not be fabricated.",
                _clock.UtcNow,
                new Dictionary<string, string> { ["provider"] = _provider.ProviderName });

        return Task.FromResult(health);
    }
}
