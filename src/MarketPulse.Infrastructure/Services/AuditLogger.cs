using MarketPulse.Core.Abstractions;
using MarketPulse.Core.Models;
using MarketPulse.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MarketPulse.Infrastructure.Services;

public sealed class AuditLogger : IAuditLogger
{
    private readonly MarketPulseDbContext _dbContext;
    private readonly IClock _clock;
    private readonly ILogger<AuditLogger> _logger;

    public AuditLogger(MarketPulseDbContext dbContext, IClock clock, ILogger<AuditLogger> logger)
    {
        _dbContext = dbContext;
        _clock = clock;
        _logger = logger;
    }

    public async Task WriteAsync(
        string actor,
        string action,
        string resource,
        string details,
        bool success,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var entity = new AuditLogEntity
        {
            OccurredAtUtc = _clock.UtcNow,
            Actor = Truncate(actor, 128),
            Action = Truncate(action, 128),
            Resource = Truncate(resource, 256),
            Details = Truncate(details, 4000),
            CorrelationId = correlationId is null ? null : Truncate(correlationId, 64),
            Success = success
        };

        _dbContext.AuditLogs.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation(
            "Audit {Action} on {Resource} by {Actor}. Success={Success}",
            entity.Action,
            entity.Resource,
            entity.Actor,
            entity.Success);
    }

    public async Task<IReadOnlyList<AuditLogRecord>> GetRecentAsync(int take, CancellationToken cancellationToken)
    {
        var boundedTake = Math.Clamp(take, 1, 200);
        var rows = await _dbContext.AuditLogs
            .AsNoTracking()
            .OrderByDescending(x => x.OccurredAtUtc)
            .Take(boundedTake)
            .ToListAsync(cancellationToken);

        return rows.Select(x => new AuditLogRecord(
            x.Id,
            x.OccurredAtUtc,
            x.Actor,
            x.Action,
            x.Resource,
            x.Details,
            x.CorrelationId,
            x.Success)).ToList();
    }

    private static string Truncate(string value, int maxLength)
        => value.Length <= maxLength ? value : value[..maxLength];
}
