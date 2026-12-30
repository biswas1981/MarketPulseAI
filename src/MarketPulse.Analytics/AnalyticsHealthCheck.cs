using MarketPulse.Core.Abstractions;
using MarketPulse.Core.Models;
using MarketPulse.MarketData;

namespace MarketPulse.Analytics;

public sealed class AnalyticsHealthCheck : IModuleHealthCheck
{
    private readonly IMarketDataProvider _marketDataProvider;
    private readonly IClock _clock;

    public AnalyticsHealthCheck(IMarketDataProvider marketDataProvider, IClock clock)
    {
        _marketDataProvider = marketDataProvider;
        _clock = clock;
    }

    public string ModuleName => "MarketPulse.Analytics";

    public Task<ModuleHealth> CheckAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var state = _marketDataProvider.IsConfigured ? HealthState.Degraded : HealthState.NotConfigured;
        var summary = _marketDataProvider.IsConfigured
            ? "Analytics is wired, but live analysis waits for the authorized market data adapter."
            : "Analytics is idle because no authorized market data is available.";

        return Task.FromResult(new ModuleHealth(ModuleName, state, summary, _clock.UtcNow));
    }
}
