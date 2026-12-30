using System.Diagnostics;
using System.Text.Json;

namespace MarketPulse.API.Middleware;

public sealed class GlobalExceptionMiddleware
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            var correlationId = context.TraceIdentifier;
            _logger.LogError(
                ex,
                "Unhandled exception for {Method} {Path} (correlation {CorrelationId})",
                context.Request.Method,
                context.Request.Path.Value,
                correlationId);

            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/problem+json";

            var problem = new
            {
                type = "https://httpstatuses.com/500",
                title = "An unexpected error occurred.",
                status = StatusCodes.Status500InternalServerError,
                detail = _environment.IsDevelopment() ? ex.Message : "Contact an administrator if the problem continues.",
                correlationId,
                traceId = Activity.Current?.Id ?? correlationId
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(problem, SerializerOptions));
        }
    }
}