namespace MarketPulse.Core.Models;

public enum MarketDataFreshness
{
    Unknown = 0,
    RealTime = 1,
    Delayed = 2,
    Historical = 3
}

public sealed record DataProvenance(
    string SourceName,
    string SourceType,
    MarketDataFreshness Freshness,
    DateTimeOffset RetrievedAtUtc,
    DateTimeOffset? AsOfUtc,
    string? LicenseOrAuthorizationNote);
