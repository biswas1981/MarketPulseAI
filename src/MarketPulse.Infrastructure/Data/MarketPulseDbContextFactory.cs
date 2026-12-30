using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MarketPulse.Infrastructure.Data;

public sealed class MarketPulseDbContextFactory : IDesignTimeDbContextFactory<MarketPulseDbContext>
{
    public MarketPulseDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("MARKETPULSE_SQL")
            ?? "Server=localhost;Database=MarketPulseAI;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true";

        var options = new DbContextOptionsBuilder<MarketPulseDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new MarketPulseDbContext(options);
    }
}
