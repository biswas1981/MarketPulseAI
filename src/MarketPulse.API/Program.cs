using Hangfire;
using MarketPulse.Agents;
using MarketPulse.Analytics;
using MarketPulse.API.Extensions;
using MarketPulse.API.Hubs;
using MarketPulse.API.Jobs;
using MarketPulse.API.Middleware;
using MarketPulse.API.Services;
using MarketPulse.Core;
using MarketPulse.Core.Commands;
using MarketPulse.Core.Options;
using MarketPulse.Infrastructure;
using MarketPulse.Infrastructure.Data;
using MarketPulse.MarketData;
using MarketPulse.Reporting;
using MarketPulse.VideoStudio;
using MarketPulse.YouTube;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Serilog;

var repoRoot = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", ".."));

var builder = WebApplication.CreateBuilder(args);
builder.Configuration
    .AddJsonFile(Path.Combine(repoRoot, "config", "marketpulse.shared.json"), optional: true, reloadOnChange: true)
    .AddEnvironmentVariables(prefix: "MARKETPULSE_");

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", "MarketPulse.API")
    .WriteTo.Console());

builder.Services.AddMarketPulseCore();
builder.Services.AddMarketPulseInfrastructure(builder.Configuration);
builder.Services.AddMarketPulseMarketData();
builder.Services.AddMarketPulseAnalytics();
builder.Services.AddMarketPulseAgents();
builder.Services.AddMarketPulseReporting();
builder.Services.AddMarketPulseVideoStudio();
builder.Services.AddMarketPulseYouTube();
builder.Services.AddMarketPulseAuthentication(builder.Configuration);
builder.Services.AddMarketPulseHealthChecks(builder.Configuration);
builder.Services.AddScoped<SystemStatusService>();
builder.Services.AddScoped<DashboardBroadcastJob>();
builder.Services.AddScoped<ICommandProgressNotifier, CommandProgressNotifier>();
builder.Services.AddScoped<ICommandWorkflowExecutor, CommandWorkflowExecutor>();
builder.Services.AddScoped<CommandExecutionJob>();

builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();
builder.Services.AddCors(options =>
{
    options.AddPolicy("Dashboard", policy =>
        policy.WithOrigins(
                "http://localhost:5174",
                "https://localhost:5174",
                "http://127.0.0.1:5174")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials());
});

var app = builder.Build();

var marketPulseOptions = app.Configuration.GetSection(MarketPulseOptions.SectionName).Get<MarketPulseOptions>()
    ?? new MarketPulseOptions();

if (marketPulseOptions.ApplyMigrationsOnStartup)
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<MarketPulseDbContext>();
    await dbContext.Database.MigrateAsync();
}

app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseHangfireDashboard("/hangfire");
}

app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseCors("Dashboard");
app.UseAuthentication();
app.UseMiddleware<AuditMiddleware>();
app.UseAuthorization();

app.MapControllers();
app.MapHub<DashboardHub>("/hubs/dashboard");
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = check => check.Tags.Contains("live") });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });

using (var scope = app.Services.CreateScope())
{
    var recurringJobs = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();
    recurringJobs.AddOrUpdate<DashboardBroadcastJob>(
        "dashboard-status-broadcast",
        job => job.ExecuteAsync(),
        Cron.Minutely());
}

app.Run();

public partial class Program;