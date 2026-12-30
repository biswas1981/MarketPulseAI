using MarketPulse.Core.Commands;

namespace MarketPulse.API.Jobs;

public sealed class CommandExecutionJob
{
    private readonly ICommandWorkflowExecutor _executor;

    public CommandExecutionJob(ICommandWorkflowExecutor executor)
    {
        _executor = executor;
    }

    public async Task ExecuteAsync(Guid commandId)
    {
        await _executor.ExecuteAsync(commandId, CancellationToken.None);
    }
}