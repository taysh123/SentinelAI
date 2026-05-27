using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Alerts.Infrastructure.Hubs;

[Authorize]
public sealed class AlertHub : Hub
{
    public const string GroupAll      = "alerts:severity:all";
    public const string GroupCritical = "alerts:severity:critical";
    public const string GroupHigh     = "alerts:severity:high";
    public const string GroupMedium   = "alerts:severity:medium";

    public async Task SubscribeToAlerts(int minSeverity)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupAll);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupCritical);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupHigh);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupMedium);

        // All subscribers always join the "all" group
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupAll);

        if (minSeverity <= 60)
            await Groups.AddToGroupAsync(Context.ConnectionId, GroupMedium);
        if (minSeverity <= 80)
            await Groups.AddToGroupAsync(Context.ConnectionId, GroupHigh);
        if (minSeverity <= 90)
            await Groups.AddToGroupAsync(Context.ConnectionId, GroupCritical);
    }

    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupAll);
        await base.OnConnectedAsync();
    }
}
