using MarketPulse.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace MarketPulse.MarketData;

public static class DependencyInjection
{
    public static IServiceCollection AddMarketPulseMarketData(this IServiceCollection services)
    {
        services.AddSingleton<IMarketDataProvider, UnconfiguredMarketDataProvider>();
        services.AddScoped<IModuleHealthCheck, MarketDataHealthCheck>();
        return services;
    }
}
