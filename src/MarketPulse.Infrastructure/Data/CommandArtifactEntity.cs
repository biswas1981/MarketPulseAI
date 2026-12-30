namespace MarketPulse.Infrastructure.Data;

public sealed class CommandArtifactEntity
{
    public Guid Id { get; set; }

    public Guid CommandId { get; set; }

    public CommandEntity Command { get; set; } = null!;

    public string ArtifactType { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string RelativePath { get; set; } = string.Empty;

    public string ContentType { get; set; } = "application/octet-stream";

    public long SizeBytes { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }
}