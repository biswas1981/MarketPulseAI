using MarketPulse.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace MarketPulse.YouTube;

public static class DependencyInjection
{
    public static IServiceCollection AddMarketPulseYouTube(this IServiceCollection services)
    {
        services.AddScoped<IModuleHealthCheck, YouTubeHealthCheck>();
        return services;
    }
}
