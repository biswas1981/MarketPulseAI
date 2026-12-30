using MarketPulse.Core.Models;

namespace MarketPulse.Core.Abstractions;

public interface IAuditLogger
{
    Task WriteAsync(
        string actor,
        string action,
        string resource,
        string details,
        bool success,
        string? correlationId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<AuditLogRecord>> GetRecentAsync(int take, CancellationToken cancellationToken);
}
