namespace MarketPulse.Core.Commands;

public interface IExecutionPlanBuilder
{
    IReadOnlyList<PlannedStep> BuildPlan(CommandClassificationResult classification);
}

public sealed class PlannedStep
{
    public required int Sequence { get; init; }

    public required string StepKey { get; init; }

    public required string Title { get; init; }

    public required string Description { get; init; }
}