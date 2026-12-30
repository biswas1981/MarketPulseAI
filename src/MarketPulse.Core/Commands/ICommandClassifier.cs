namespace MarketPulse.Core.Commands;

public interface ICommandClassifier
{
    CommandClassificationResult Classify(string rawText);
}

public sealed class CommandClassificationResult
{
    public required string PrimaryIntent { get; init; }

    public required IReadOnlyList<string> DetectedIntents { get; init; }

    public required IReadOnlyList<string> Symbols { get; init; }

    public required IReadOnlyList<string> Regions { get; init; }

    public required bool RequiresPublishApproval { get; init; }

    public required string Summary { get; init; }

    public required bool IsValid { get; init; }

    public string? ValidationError { get; init; }
}