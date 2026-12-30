namespace MarketPulse.Core.Models;

public sealed record CapabilityDescriptor(
    string Id,
    string Name,
    string Module,
    string Status,
    string Notes);
