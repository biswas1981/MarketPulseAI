using MarketPulse.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace MarketPulse.Analytics;

public static class DependencyInjection
{
    public static IServiceCollection AddMarketPulseAnalytics(this IServiceCollection services)
    {
        services.AddScoped<IModuleHealthCheck, AnalyticsHealthCheck>();
        return services;
    }
}
