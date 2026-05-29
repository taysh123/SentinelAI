using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace Alerts.Infrastructure.Hubs;

[Authorize]
public sealed class AlertHub(ILogger<AlertHub> logger) : Hub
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

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupAll);

        if (minSeverity <= 60)
            await Groups.AddToGroupAsync(Context.ConnectionId, GroupMedium);
        if (minSeverity <= 80)
            await Groups.AddToGroupAsync(Context.ConnectionId, GroupHigh);
        if (minSeverity <= 90)
            await Groups.AddToGroupAsync(Context.ConnectionId, GroupCritical);

        logger.LogInformation(
            "Hub client {ConnectionId} subscribed at minSeverity={MinSeverity}",
            Context.ConnectionId, minSeverity);
    }

    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupAll);
        logger.LogInformation(
            "Hub client connected: {ConnectionId} (user={User})",
            Context.ConnectionId,
            Context.User?.Identity?.Name ?? "anonymous");
        await base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        if (exception is null)
            logger.LogInformation("Hub client disconnected: {ConnectionId}", Context.ConnectionId);
        else
            logger.LogWarning(exception, "Hub client disconnected with error: {ConnectionId}", Context.ConnectionId);

        return base.OnDisconnectedAsync(exception);
    }
}
