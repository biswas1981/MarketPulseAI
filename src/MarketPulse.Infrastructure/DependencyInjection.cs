using Hangfire;
using Hangfire.SqlServer;
using MarketPulse.Core.Abstractions;
using MarketPulse.Core.Options;
using MarketPulse.Infrastructure.Commands;
using MarketPulse.Infrastructure.Data;
using MarketPulse.Infrastructure.Health;
using MarketPulse.Infrastructure.Llm;
using MarketPulse.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MarketPulse.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddMarketPulseInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<MarketPulseOptions>(configuration.GetSection(MarketPulseOptions.SectionName));

        var connectionString = configuration.GetConnectionString("MarketPulse")
            ?? throw new InvalidOperationException("Connection string 'MarketPulse' is missing.");

        services.AddDbContext<MarketPulseDbContext>(options => options.UseSqlServer(connectionString));
        services.AddDbContextFactory<MarketPulseDbContext>(
            options => options.UseSqlServer(connectionString),
            ServiceLifetime.Scoped);
        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<IAuditLogger, AuditLogger>();
        services.AddScoped<CommandService>();
        services.AddScoped<CommandWorkflowStore>();
        services.AddScoped<ILlmClient, UnconfiguredLlmClient>();
        services.AddScoped<IModuleHealthCheck, DatabaseHealthCheck>();
        services.AddScoped<IModuleHealthCheck, LlmHealthCheck>();
        services.AddScoped<IModuleHealthCheck, PredictionEngineHealthCheck>();

        services.AddHttpClient("PredictionEngine", (provider, client) =>
        {
            var options = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<MarketPulseOptions>>().Value;
            client.BaseAddress = new Uri(options.PredictionEngineBaseUrl);
            client.Timeout = TimeSpan.FromSeconds(5);
        });

        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseSqlServerStorage(connectionString, new SqlServerStorageOptions
            {
                PrepareSchemaIfNecessary = true,
                CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
                SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
                QueuePollInterval = TimeSpan.FromSeconds(15),
                UseRecommendedIsolationLevel = true,
                DisableGlobalLocks = true
            }));

        services.AddHangfireServer();
        return services;
    }
}
