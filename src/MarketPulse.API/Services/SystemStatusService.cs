using MarketPulse.Core.Abstractions;
using MarketPulse.Core.Models;
using MarketPulse.Core.Options;
using MarketPulse.Core.Safety;
using Microsoft.Extensions.Options;

namespace MarketPulse.API.Services;

public sealed class SystemStatusService
{
    private readonly IEnumerable<IModuleHealthCheck> _healthChecks;
    private readonly IClock _clock;
    private readonly IHostEnvironment _environment;
    private readonly MarketPulseOptions _options;

    public SystemStatusService(
        IEnumerable<IModuleHealthCheck> healthChecks,
        IClock clock,
        IHostEnvironment environment,
        IOptions<MarketPulseOptions> options)
    {
        _healthChecks = healthChecks;
        _clock = clock;
        _environment = environment;
        _options = options.Value;
    }

    public async Task<SystemStatus> GetStatusAsync(CancellationToken cancellationToken)
    {
        var modules = new List<ModuleHealth>();
        foreach (var check in _healthChecks.OrderBy(x => x.ModuleName, StringComparer.OrdinalIgnoreCase))
        {
            modules.Add(await check.CheckAsync(cancellationToken));
        }

        return new SystemStatus(
            _options.ApplicationName,
            _environment.EnvironmentName,
            _clock.UtcNow,
            Aggregate(modules),
            modules,
            SafetyPolicy.Snapshot,
            SafetyPolicy.ForecastDisclaimer);
    }

    public IReadOnlyList<CapabilityDescriptor> GetCapabilities()
    {
        return
        [
            new("market-data", "Collect authorized stock market data", "MarketPulse.MarketData", "Foundation", "Provider adapter is not connected yet. Prices are never invented."),
            new("news", "Collect financial news", "MarketPulse.MarketData", "Planned", "Requires an authorized news source."),
            new("analysis", "Analyze market trends and individual stocks", "MarketPulse.Analytics", "Planned", "Depends on stored authorized market data."),
            new("forecasts", "Generate evidence-based scenarios and forecasts", "MarketPulse.Analytics", "Planned", "Forecasts will include uncertainty and will not be presented as guaranteed."),
            new("forecast-review", "Compare previous forecasts with actual results", "MarketPulse.Analytics", "Planned", "Requires stored forecasts and later actuals."),
            new("reports", "Generate daily financial reports", "MarketPulse.Reporting", "Planned", "Depends on collected data and analysis."),
            new("pptx", "Generate PowerPoint presentations", "MarketPulse.Reporting", "Planned", "Depends on daily reports."),
            new("scripts", "Create YouTube scripts and Shorts", "MarketPulse.Agents", "Planned", "Requires a configured LLM provider."),
            new("voice", "Generate professional voice-overs", "MarketPulse.VideoStudio", "Planned", "Requires a selected TTS provider."),
            new("video", "Produce videos automatically", "MarketPulse.VideoStudio", "Blocked", "FFmpeg must be installed before video assembly can run."),
            new("thumbnails", "Generate thumbnails, titles, descriptions and tags", "MarketPulse.YouTube", "Planned", "Depends on approved scripts and branding rules."),
            new("publish", "Schedule and publish approved videos to YouTube", "MarketPulse.YouTube", "Guarded", "Explicit user approval is mandatory."),
            new("youtube-analytics", "Track YouTube performance", "MarketPulse.YouTube", "Planned", "Requires YouTube Analytics authorization."),
            new("quality", "Evaluate research, forecast and video quality", "MarketPulse.Analytics", "Planned", "Uses measurable feedback, not invented scores."),
            new("improve", "Improve processes using measurable feedback", "MarketPulse.Agents", "Planned", "Production model parameters cannot change without validation.")
        ];
    }

    private static HealthState Aggregate(IReadOnlyList<ModuleHealth> modules)
    {
        if (modules.Any(x => x.State == HealthState.Unhealthy))
        {
            return HealthState.Unhealthy;
        }

        if (modules.Any(x => x.State is HealthState.Degraded or HealthState.NotConfigured))
        {
            return HealthState.Degraded;
        }

        return HealthState.Healthy;
    }
}
