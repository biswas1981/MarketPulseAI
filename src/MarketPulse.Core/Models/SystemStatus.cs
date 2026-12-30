namespace MarketPulse.Core.Models;

public sealed record SystemStatus(
    string ApplicationName,
    string EnvironmentName,
    DateTimeOffset CheckedAtUtc,
    HealthState OverallState,
    IReadOnlyList<ModuleHealth> Modules,
    SafetySnapshot Safety,
    string Disclaimer);
