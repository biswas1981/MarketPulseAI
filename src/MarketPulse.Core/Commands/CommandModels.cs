namespace MarketPulse.Core.Commands;

public sealed class SubmitCommandRequest
{
    public string Text { get; set; } = string.Empty;
}

public sealed class CommandClassificationDto
{
    public required string PrimaryIntent { get; init; }

    public required IReadOnlyList<string> DetectedIntents { get; init; }

    public required IReadOnlyList<string> Symbols { get; init; }

    public required IReadOnlyList<string> Regions { get; init; }

    public required bool RequiresPublishApproval { get; init; }

    public required string Summary { get; init; }
}

public sealed class ExecutionPlanStepDto
{
    public required int Sequence { get; init; }

    public required string StepKey { get; init; }

    public required string Title { get; init; }

    public required string Description { get; init; }
}

public sealed class CommandArtifactDto
{
    public required Guid Id { get; init; }

    public required string ArtifactType { get; init; }

    public required string FileName { get; init; }

    public required string RelativePath { get; init; }

    public required string ContentType { get; init; }

    public long SizeBytes { get; init; }

    public DateTimeOffset CreatedAtUtc { get; init; }

    public string? DownloadUrl { get; init; }
}

public sealed class CommandStepDto
{
    public required int Sequence { get; init; }

    public required string StepKey { get; init; }

    public required string Title { get; init; }

    public required string Status { get; init; }

    public string? LogOutput { get; init; }

    public string? ErrorMessage { get; init; }

    public DateTimeOffset? StartedAtUtc { get; init; }

    public DateTimeOffset? CompletedAtUtc { get; init; }
}

public sealed class CommandSummaryDto
{
    public required Guid Id { get; init; }

    public required string RawText { get; init; }

    public required string Status { get; init; }

    public required string PrimaryIntent { get; init; }

    public int ProgressPercent { get; init; }

    public string? CurrentTask { get; init; }

    public DateTimeOffset CreatedAtUtc { get; init; }

    public DateTimeOffset? CompletedAtUtc { get; init; }
}

public sealed class CommandDetailDto
{
    public required Guid Id { get; init; }

    public required string RawText { get; init; }

    public required string Status { get; init; }

    public int ProgressPercent { get; init; }

    public string? CurrentTask { get; init; }

    public string? CurrentStepKey { get; init; }

    public required CommandClassificationDto Classification { get; init; }

    public required IReadOnlyList<ExecutionPlanStepDto> PlanPreview { get; init; }

    public required IReadOnlyList<CommandStepDto> Steps { get; init; }

    public required IReadOnlyList<CommandArtifactDto> Artifacts { get; init; }

    public required IReadOnlyList<string> ExecutionLog { get; init; }

    public string? ErrorMessage { get; init; }

    public bool RequiresApproval { get; init; }

    public bool CanApprove { get; init; }

    public bool CanCancel { get; init; }

    public DateTimeOffset CreatedAtUtc { get; init; }

    public DateTimeOffset? ApprovedAtUtc { get; init; }

    public DateTimeOffset? StartedAtUtc { get; init; }

    public DateTimeOffset? CompletedAtUtc { get; init; }
}

public sealed class ApproveCommandRequest
{
    public string? ApprovedBy { get; set; }
}