namespace MarketPulse.Core.Commands;

public interface ICommandWorkflowExecutor
{
    Task ExecuteAsync(Guid commandId, CancellationToken cancellationToken);
}