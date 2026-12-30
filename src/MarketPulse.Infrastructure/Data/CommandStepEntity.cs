namespace MarketPulse.Infrastructure.Data;

public sealed class CommandStepEntity
{
    public long Id { get; set; }

    public Guid CommandId { get; set; }

    public CommandEntity Command { get; set; } = null!;

    public int Sequence { get; set; }

    public string StepKey { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public string? LogOutput { get; set; }

    public string? ErrorMessage { get; set; }

    public DateTimeOffset? StartedAtUtc { get; set; }

    public DateTimeOffset? CompletedAtUtc { get; set; }
}