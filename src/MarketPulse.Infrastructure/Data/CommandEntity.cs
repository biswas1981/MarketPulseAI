namespace MarketPulse.Infrastructure.Data;

public sealed class CommandEntity
{
    public Guid Id { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public string RawText { get; set; } = string.Empty;

    public string PrimaryIntent { get; set; } = string.Empty;

    public string DetectedIntentsJson { get; set; } = "[]";

    public string SymbolsJson { get; set; } = "[]";

    public string RegionsJson { get; set; } = "[]";

    public string ClassificationSummary { get; set; } = string.Empty;

    public bool RequiresPublishApproval { get; set; }

    public string Status { get; set; } = string.Empty;

    public int ProgressPercent { get; set; }

    public string? CurrentStepKey { get; set; }

    public string? CurrentTask { get; set; }

    public bool RequiresApproval { get; set; }

    public string? ApprovedBy { get; set; }

    public DateTimeOffset? ApprovedAtUtc { get; set; }

    public bool CancellationRequested { get; set; }

    public DateTimeOffset? StartedAtUtc { get; set; }

    public DateTimeOffset? CompletedAtUtc { get; set; }

    public string? ErrorMessage { get; set; }

    public string ExecutionLogJson { get; set; } = "[]";

    public string? CorrelationId { get; set; }

    public ICollection<CommandStepEntity> Steps { get; set; } = new List<CommandStepEntity>();

    public ICollection<CommandArtifactEntity> Artifacts { get; set; } = new List<CommandArtifactEntity>();
}