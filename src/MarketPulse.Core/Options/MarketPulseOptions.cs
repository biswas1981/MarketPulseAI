namespace MarketPulse.Core.Options;

public sealed class MarketPulseOptions
{
    public const string SectionName = "MarketPulse";

    public string ApplicationName { get; set; } = "MarketPulse AI";

    public string StorageRoot { get; set; } = "storage";

    public string PredictionEngineBaseUrl { get; set; } = "http://localhost:8090";

    public bool ApplyMigrationsOnStartup { get; set; } = true;

  /// <summary>
    /// When true, approved commands execute inline (used by integration tests).
    /// </summary>
    public bool RunCommandJobsSynchronously { get; set; }

    public bool DebugSkipWorkflowExecution { get; set; }

    public MarketDataOptions MarketData { get; set; } = new();

    public LlmOptions Llm { get; set; } = new();

    public YouTubeOptions YouTube { get; set; } = new();

    public VideoStudioOptions VideoStudio { get; set; } = new();

    public AuthenticationOptions Authentication { get; set; } = new();
}

public sealed class MarketDataOptions
{
    public string Provider { get; set; } = "None";

    public string? ApiKey { get; set; }

    public string? BaseUrl { get; set; }
}

public sealed class LlmOptions
{
    public string Provider { get; set; } = "None";

    public string? ApiKey { get; set; }

    public string? BaseUrl { get; set; }

    public string Model { get; set; } = "gpt-4o-mini";
}

public sealed class YouTubeOptions
{
    public string? ClientId { get; set; }

    public string? ClientSecret { get; set; }

    public string? RefreshToken { get; set; }
}

public sealed class VideoStudioOptions
{
    public string FfmpegPath { get; set; } = "ffmpeg";

    public string MediaRoot { get; set; } = "storage/media";
}
