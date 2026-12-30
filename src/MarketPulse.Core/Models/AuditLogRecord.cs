namespace MarketPulse.Core.Models;

public sealed record AuditLogRecord(
    long Id,
    DateTimeOffset OccurredAtUtc,
    string Actor,
    string Action,
    string Resource,
    string Details,
    string? CorrelationId,
    bool Success);
