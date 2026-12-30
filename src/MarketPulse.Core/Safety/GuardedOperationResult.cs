namespace MarketPulse.Core.Safety;

public sealed record GuardedOperationResult(bool Allowed, string Reason)
{
    public static GuardedOperationResult Allow(string reason = "Allowed") => new(true, reason);

    public static GuardedOperationResult Deny(string reason) => new(false, reason);
}
