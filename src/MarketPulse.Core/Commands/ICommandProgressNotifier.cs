namespace MarketPulse.Core.Commands;

public interface ICommandProgressNotifier
{
    Task NotifyUpdatedAsync(CommandDetailDto command, CancellationToken cancellationToken);
}