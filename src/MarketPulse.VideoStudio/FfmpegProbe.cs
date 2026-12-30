using System.Diagnostics;
using MarketPulse.Core.Options;
using Microsoft.Extensions.Options;

namespace MarketPulse.VideoStudio;

public sealed record FfmpegProbeResult(bool Available, string Executable, string? VersionLine, string? Error);

public interface IFfmpegProbe
{
    Task<FfmpegProbeResult> ProbeAsync(CancellationToken cancellationToken);
}

public sealed class FfmpegProbe : IFfmpegProbe
{
    private readonly VideoStudioOptions _options;

    public FfmpegProbe(IOptions<MarketPulseOptions> options)
    {
        _options = options.Value.VideoStudio;
    }

    public async Task<FfmpegProbeResult> ProbeAsync(CancellationToken cancellationToken)
    {
        var executable = string.IsNullOrWhiteSpace(_options.FfmpegPath) ? "ffmpeg" : _options.FfmpegPath;

        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = executable,
                    Arguments = "-version",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            if (!process.Start())
            {
                return new FfmpegProbeResult(false, executable, null, "FFmpeg process failed to start.");
            }

            var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);
            var output = await outputTask;
            var firstLine = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();

            return process.ExitCode == 0
                ? new FfmpegProbeResult(true, executable, firstLine, null)
                : new FfmpegProbeResult(false, executable, firstLine, $"FFmpeg exited with code {process.ExitCode}.");
        }
        catch (Exception ex)
        {
            return new FfmpegProbeResult(false, executable, null, ex.Message);
        }
    }
}
