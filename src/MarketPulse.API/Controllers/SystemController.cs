using MarketPulse.API.Hubs;
using MarketPulse.API.Services;
using MarketPulse.Core.Abstractions;
using MarketPulse.Core.Safety;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace MarketPulse.API.Controllers;

[ApiController]
[Route("api/system")]
public sealed class SystemController : ControllerBase
{
    private readonly SystemStatusService _statusService;
    private readonly IAuditLogger _auditLogger;
    private readonly IHubContext<DashboardHub> _hubContext;

    public SystemController(
        SystemStatusService statusService,
        IAuditLogger auditLogger,
        IHubContext<DashboardHub> hubContext)
    {
        _statusService = statusService;
        _auditLogger = auditLogger;
        _hubContext = hubContext;
    }

    [HttpGet("status")]
    public async Task<IActionResult> GetStatus(CancellationToken cancellationToken)
    {
        var status = await _statusService.GetStatusAsync(cancellationToken);
        return Ok(status);
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        var status = await _statusService.GetStatusAsync(cancellationToken);
        await _hubContext.Clients.All.SendAsync(DashboardHub.StatusUpdated, status, cancellationToken);
        await _auditLogger.WriteAsync(
            "dashboard",
            "system.refresh",
            "system.status",
            $"Manual refresh completed with overall state {status.OverallState}.",
            true,
            HttpContext.TraceIdentifier,
            cancellationToken);
        return Ok(status);
    }

    [HttpGet("capabilities")]
    public IActionResult GetCapabilities()
    {
        return Ok(_statusService.GetCapabilities());
    }

    [HttpGet("safety")]
    public IActionResult GetSafety()
    {
        return Ok(new
        {
            policy = SafetyPolicy.Snapshot,
            disclaimer = SafetyPolicy.ForecastDisclaimer
        });
    }
}
