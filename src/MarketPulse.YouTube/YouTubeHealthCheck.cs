using MarketPulse.Core.Abstractions;
using MarketPulse.Core.Models;
using MarketPulse.Core.Options;
using Microsoft.Extensions.Options;

namespace MarketPulse.YouTube;

public sealed class YouTubeHealthCheck : IModuleHealthCheck
{
    private readonly YouTubeOptions _options;
    private readonly IClock _clock;

    public YouTubeHealthCheck(IOptions<MarketPulseOptions> options, IClock clock)
    {
        _options = options.Value.YouTube;
        _clock = clock;
    }

    public string ModuleName => "MarketPulse.YouTube";

    public Task<ModuleHealth> CheckAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var configured = !string.IsNullOrWhiteSpace(_options.ClientId)
            && !string.IsNullOrWhiteSpace(_options.ClientSecret);

        var health = configured
            ? new ModuleHealth(
                ModuleName,
                HealthState.Degraded,
                "YouTube OAuth credentials are present. Publishing still requires explicit user approval and a later adapter prompt.",
                _clock.UtcNow)
            : new ModuleHealth(
                ModuleName,
                HealthState.NotConfigured,
                "YouTube OAuth is not configured. Publishing is disabled.",
                _clock.UtcNow);

        return Task.FromResult(health);
    }
}
