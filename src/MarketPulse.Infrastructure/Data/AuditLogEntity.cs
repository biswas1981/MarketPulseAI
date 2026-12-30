namespace MarketPulse.Infrastructure.Data;

public sealed class AuditLogEntity
{
    public long Id { get; set; }

    public DateTimeOffset OccurredAtUtc { get; set; }

    public string Actor { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public string Resource { get; set; } = string.Empty;

    public string Details { get; set; } = string.Empty;

    public string? CorrelationId { get; set; }

    public bool Success { get; set; }
}
