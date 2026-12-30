using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace MarketPulse.IntegrationTests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:MarketPulse"] =
                    "Server=localhost;Database=MarketPulseAI_Tests;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true",
                ["MarketPulse:ApplyMigrationsOnStartup"] = "true",
                ["MarketPulse:PredictionEngineBaseUrl"] = "http://localhost:8090",
                ["MarketPulse:RunCommandJobsSynchronously"] = "true"
            });
        });
    }
}
