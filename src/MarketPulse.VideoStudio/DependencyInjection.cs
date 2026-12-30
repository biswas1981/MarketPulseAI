using MarketPulse.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace MarketPulse.VideoStudio;

public static class DependencyInjection
{
    public static IServiceCollection AddMarketPulseVideoStudio(this IServiceCollection services)
    {
        services.AddSingleton<IFfmpegProbe, FfmpegProbe>();
        services.AddScoped<IModuleHealthCheck, VideoStudioHealthCheck>();
        return services;
    }
}
