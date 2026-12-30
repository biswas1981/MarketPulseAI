using MarketPulse.Agents.Commands;
using MarketPulse.Core.Abstractions;
using MarketPulse.Core.Commands;
using Microsoft.Extensions.DependencyInjection;

namespace MarketPulse.Agents;

public static class DependencyInjection
{
    public static IServiceCollection AddMarketPulseAgents(this IServiceCollection services)
    {
        services.AddScoped<IModuleHealthCheck, AgentsHealthCheck>();
        services.AddSingleton<ICommandClassifier, CommandClassifier>();
        services.AddSingleton<IExecutionPlanBuilder, ExecutionPlanBuilder>();
        return services;
    }
}
