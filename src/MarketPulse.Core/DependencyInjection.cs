using MarketPulse.Core.Options;
using Microsoft.Extensions.DependencyInjection;

namespace MarketPulse.Core;

public static class DependencyInjection
{
    public static IServiceCollection AddMarketPulseCore(this IServiceCollection services)
    {
        services.AddOptions<MarketPulseOptions>();
        return services;
    }
}
