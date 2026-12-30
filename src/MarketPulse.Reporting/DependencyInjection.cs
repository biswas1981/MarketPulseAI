using MarketPulse.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace MarketPulse.Reporting;

public static class DependencyInjection
{
    public static IServiceCollection AddMarketPulseReporting(this IServiceCollection services)
    {
        services.AddScoped<IModuleHealthCheck, ReportingHealthCheck>();
        return services;
    }
}
