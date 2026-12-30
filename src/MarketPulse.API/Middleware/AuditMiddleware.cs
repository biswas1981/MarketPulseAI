using MarketPulse.Core.Abstractions;

namespace MarketPulse.API.Middleware;

public sealed class AuditMiddleware
{
    private readonly RequestDelegate _next;

    public AuditMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IAuditLogger auditLogger)
    {
        var correlationId = context.TraceIdentifier;
        context.Response.Headers["X-Correlation-Id"] = correlationId;

        try
        {
            await _next(context);

            if (ShouldAudit(context))
            {
                await auditLogger.WriteAsync(
                    "api",
                    context.Request.Method,
                    context.Request.Path.Value ?? "/",
                    $"HTTP {context.Response.StatusCode}",
                    context.Response.StatusCode < 500,
                    correlationId,
                    context.RequestAborted);
            }
        }
        catch (Exception ex)
        {
            if (ShouldAudit(context))
            {
                await auditLogger.WriteAsync(
                    "api",
                    context.Request.Method,
                    context.Request.Path.Value ?? "/",
                    ex.Message,
                    false,
                    correlationId,
                    CancellationToken.None);
            }

            throw;
        }
    }

    private static bool ShouldAudit(HttpContext context)
    {
        var path = context.Request.Path.Value ?? string.Empty;
        return path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase)
            && !path.StartsWith("/api/health", StringComparison.OrdinalIgnoreCase);
    }
}
