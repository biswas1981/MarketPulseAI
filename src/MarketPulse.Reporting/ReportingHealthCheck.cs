using MarketPulse.Core.Abstractions;
using MarketPulse.Core.Models;

namespace MarketPulse.Reporting;

public sealed class ReportingHealthCheck : IModuleHealthCheck
{
    private readonly IClock _clock;

    public ReportingHealthCheck(IClock clock)
    {
        _clock = clock;
    }

    public string ModuleName => "MarketPulse.Reporting";

    public Task<ModuleHealth> CheckAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(new ModuleHealth(
            ModuleName,
            HealthState.NotConfigured,
            "Daily reports and PowerPoint generation are scheduled for a later prompt and require authorized market data.",
            _clock.UtcNow));
    }
}
