using MarketPulse.Agents;
using MarketPulse.Core.Abstractions;
using MarketPulse.YouTube;
using Microsoft.AspNetCore.Mvc;

namespace MarketPulse.API.Controllers;

public sealed record AgentInstructionRequest(string Instruction);

public sealed record PublishGuardRequest(PublishApprovalState ApprovalState, bool ExplicitUserApproval);

[ApiController]
[Route("api/safety")]
public sealed class SafetyController : ControllerBase
{
    private readonly IAuditLogger _auditLogger;

    public SafetyController(IAuditLogger auditLogger)
    {
        _auditLogger = auditLogger;
    }

    [HttpPost("agent-guard")]
    public async Task<IActionResult> EvaluateAgentInstruction(
        [FromBody] AgentInstructionRequest request,
        CancellationToken cancellationToken)
    {
        var result = AgentSafetyGuard.Evaluate(request.Instruction);
        await _auditLogger.WriteAsync(
            "dashboard",
            "agent.guard",
            "safety.agent",
            result.Reason,
            result.Allowed,
            HttpContext.TraceIdentifier,
            cancellationToken);

        return result.Allowed ? Ok(result) : UnprocessableEntity(result);
    }

    [HttpPost("publish-guard")]
    public async Task<IActionResult> EvaluatePublish(
        [FromBody] PublishGuardRequest request,
        CancellationToken cancellationToken)
    {
        var result = YouTubePublishGuard.Evaluate(request.ApprovalState, request.ExplicitUserApproval);
        await _auditLogger.WriteAsync(
            "dashboard",
            "youtube.publish.guard",
            "safety.publish",
            result.Reason,
            result.Allowed,
            HttpContext.TraceIdentifier,
            cancellationToken);

        return result.Allowed ? Ok(result) : UnprocessableEntity(result);
    }
}
