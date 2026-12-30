namespace MarketPulse.Core.Models;

public sealed record ModuleHealth(
    string ModuleName,
    HealthState State,
    string Summary,
    DateTimeOffset CheckedAtUtc,
    IReadOnlyDictionary<string, string>? Details = null);
