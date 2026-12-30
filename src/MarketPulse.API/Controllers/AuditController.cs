using MarketPulse.Core.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace MarketPulse.API.Controllers;

[ApiController]
[Route("api/audit")]
public sealed class AuditController : ControllerBase
{
    private readonly IAuditLogger _auditLogger;

    public AuditController(IAuditLogger auditLogger)
    {
        _auditLogger = auditLogger;
    }

    [HttpGet]
    public async Task<IActionResult> GetRecent([FromQuery] int take = 50, CancellationToken cancellationToken = default)
    {
        var rows = await _auditLogger.GetRecentAsync(take, cancellationToken);
        return Ok(rows);
    }
}
