using MarketPulse.Core.Abstractions;
using MarketPulse.Core.Models;
using MarketPulse.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MarketPulse.Infrastructure.Health;

public sealed class DatabaseHealthCheck : IModuleHealthCheck
{
    private readonly MarketPulseDbContext _dbContext;
    private readonly IClock _clock;

    public DatabaseHealthCheck(MarketPulseDbContext dbContext, IClock clock)
    {
        _dbContext = dbContext;
        _clock = clock;
    }

    public string ModuleName => "MarketPulse.Infrastructure.Database";

    public async Task<ModuleHealth> CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            var canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);
            if (!canConnect)
            {
                return new ModuleHealth(
                    ModuleName,
                    HealthState.Unhealthy,
                    "SQL Server is unreachable.",
                    _clock.UtcNow);
            }

            var auditCount = await _dbContext.AuditLogs.CountAsync(cancellationToken);
            return new ModuleHealth(
                ModuleName,
                HealthState.Healthy,
                "SQL Server connection succeeded.",
                _clock.UtcNow,
                new Dictionary<string, string>
                {
                    ["provider"] = _dbContext.Database.ProviderName ?? "unknown",
                    ["auditLogCount"] = auditCount.ToString()
                });
        }
        catch (Exception ex)
        {
            return new ModuleHealth(
                ModuleName,
                HealthState.Unhealthy,
                "SQL Server health check failed.",
                _clock.UtcNow,
                new Dictionary<string, string> { ["error"] = ex.Message });
        }
    }
}
