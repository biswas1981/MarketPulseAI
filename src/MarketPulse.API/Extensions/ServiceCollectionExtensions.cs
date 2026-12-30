using System.Text;
using MarketPulse.Core.Options;
using MarketPulse.Core.Security;
using MarketPulse.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace MarketPulse.API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddMarketPulseAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var authOptions = configuration
            .GetSection(MarketPulseOptions.SectionName)
            .Get<MarketPulseOptions>()
            ?.Authentication ?? new AuthenticationOptions();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = authOptions.JwtIssuer,
                    ValidAudience = authOptions.JwtAudience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(authOptions.JwtSigningKey)),
                    ClockSkew = TimeSpan.FromMinutes(2)
                };
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(
                MarketPulsePolicies.AdministratorOnly,
                policy => policy.RequireRole(MarketPulseRoles.Administrator));

            options.AddPolicy(
                MarketPulsePolicies.AnalystOrAdministrator,
                policy => policy.RequireRole(
                    MarketPulseRoles.Administrator,
                    MarketPulseRoles.Analyst));

            options.AddPolicy(
                MarketPulsePolicies.ViewerOrAbove,
                policy => policy.RequireRole(
                    MarketPulseRoles.Administrator,
                    MarketPulseRoles.Analyst,
                    MarketPulseRoles.Viewer));
        });

        return services;
    }

    public static IServiceCollection AddMarketPulseHealthChecks(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("MarketPulse");
        var healthChecks = services.AddHealthChecks();

        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            healthChecks.AddSqlServer(connectionString, name: "sqlserver", tags: ["ready", "db"]);
        }

        healthChecks.AddDbContextCheck<MarketPulseDbContext>("efcore", tags: ["ready", "db"]);
        healthChecks.AddCheck("self", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy(), tags: ["live"]);

        return services;
    }
}