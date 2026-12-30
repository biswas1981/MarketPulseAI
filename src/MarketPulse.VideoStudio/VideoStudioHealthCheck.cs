using MarketPulse.Core.Abstractions;
using MarketPulse.Core.Models;

namespace MarketPulse.VideoStudio;

public sealed class VideoStudioHealthCheck : IModuleHealthCheck
{
    private readonly IFfmpegProbe _ffmpegProbe;
    private readonly IClock _clock;

    public VideoStudioHealthCheck(IFfmpegProbe ffmpegProbe, IClock clock)
    {
        _ffmpegProbe = ffmpegProbe;
        _clock = clock;
    }

    public string ModuleName => "MarketPulse.VideoStudio";

    public async Task<ModuleHealth> CheckAsync(CancellationToken cancellationToken)
    {
        var probe = await _ffmpegProbe.ProbeAsync(cancellationToken);
        if (!probe.Available)
        {
            return new ModuleHealth(
                ModuleName,
                HealthState.Degraded,
                "FFmpeg is not available on PATH. Video production stays blocked until FFmpeg is installed.",
                _clock.UtcNow,
                new Dictionary<string, string>
                {
                    ["ffmpegPath"] = probe.Executable,
                    ["error"] = probe.Error ?? "not found"
                });
        }

        return new ModuleHealth(
            ModuleName,
            HealthState.Healthy,
            "FFmpeg is available. Full video assembly is scheduled for a later prompt.",
            _clock.UtcNow,
            new Dictionary<string, string>
            {
                ["ffmpegPath"] = probe.Executable,
                ["version"] = probe.VersionLine ?? "unknown"
            });
    }
}
