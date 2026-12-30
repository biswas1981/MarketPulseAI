using Microsoft.AspNetCore.SignalR;

namespace MarketPulse.API.Hubs;

public sealed class DashboardHub : Hub
{
    public const string StatusUpdated = "statusUpdated";

    public const string CommandUpdated = "commandUpdated";
}
