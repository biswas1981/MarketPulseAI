using MarketPulse.API.Hubs;
using MarketPulse.Core.Commands;
using MarketPulse.Infrastructure.Commands;
using Microsoft.AspNetCore.SignalR;

namespace MarketPulse.API.Services;

public sealed class CommandProgressNotifier : ICommandProgressNotifier
{
    public const string CommandUpdatedEvent = "commandUpdated";

    private readonly IHubContext<DashboardHub> _hubContext;
    private readonly CommandService _commandService;

    public CommandProgressNotifier(IHubContext<DashboardHub> hubContext, CommandService commandService)
    {
        _hubContext = hubContext;
        _commandService = commandService;
    }

    public async Task NotifyUpdatedAsync(CommandDetailDto command, CancellationToken cancellationToken)
    {
        try
        {
            await _hubContext.Clients.All.SendAsync(CommandUpdatedEvent, command, cancellationToken);
        }
        catch (Exception ex)
        {
            // Workflow persistence must succeed even if live dashboard clients are offline.
            _ = ex;
        }
    }

    public async Task NotifyByIdAsync(Guid commandId, CancellationToken cancellationToken)
    {
        var detail = await _commandService.GetAsync(commandId, cancellationToken);
        if (detail is not null)
        {
            await NotifyUpdatedAsync(detail, cancellationToken);
        }
    }
}