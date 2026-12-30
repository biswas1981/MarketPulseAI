using MarketPulse.Core.Abstractions;

namespace MarketPulse.Infrastructure.Services;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
