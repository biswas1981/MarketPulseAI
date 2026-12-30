namespace MarketPulse.Core.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
