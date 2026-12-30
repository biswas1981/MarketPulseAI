using MarketPulse.API.Hubs;
using MarketPulse.API.Services;
using MarketPulse.Core.Abstractions;
using Microsoft.AspNetCore.SignalR;

namespace MarketPulse.API.Jobs;

public sealed class DashboardBroadcastJob
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHubContext<DashboardHub> _hubContext;
    private readonly ILogger<DashboardBroadcastJob> _logger;

    public DashboardBroadcastJob(
        IServiceScopeFactory scopeFactory,
        IHubContext<DashboardHub> hubContext,
        ILogger<DashboardBroadcastJob> logger)
    {
        _scopeFactory = scopeFactory;
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task ExecuteAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var statusService = scope.ServiceProvider.GetRequiredService<SystemStatusService>();
        var auditLogger = scope.ServiceProvider.GetRequiredService<IAuditLogger>();

        try
        {
            var status = await statusService.GetStatusAsync(CancellationToken.None);
            await _hubContext.Clients.All.SendAsync(DashboardHub.StatusUpdated, status);
            await auditLogger.WriteAsync(
                "hangfire",
                "dashboard.broadcast",
                "system.status",
                $"Broadcast overall state {status.OverallState}.",
                true,
                null,
                CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Dashboard broadcast job failed.");
            await auditLogger.WriteAsync(
                "hangfire",
                "dashboard.broadcast",
                "system.status",
                ex.Message,
                false,
                null,
                CancellationToken.None);
            throw;
        }
    }
}
