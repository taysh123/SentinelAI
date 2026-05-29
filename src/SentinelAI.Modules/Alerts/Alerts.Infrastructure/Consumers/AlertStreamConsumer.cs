using Alerts.Application.Repositories;
using Alerts.Infrastructure.Hubs;
using Alerts.Infrastructure.Mapping;
using MassTransit;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using SentinelAI.SharedKernel.Messaging;

namespace Alerts.Infrastructure.Consumers;

public sealed class AlertStreamConsumer(
    IAlertReadRepository alertRepository,
    IHubContext<AlertHub> hubContext,
    ILogger<AlertStreamConsumer> logger) : IConsumer<AlertGeneratedMessage>
{
    public async Task Consume(ConsumeContext<AlertGeneratedMessage> context)
    {
        var msg = context.Message;
        var ct  = context.CancellationToken;

        var dto = await alertRepository.GetByIdAsync(msg.AlertId, ct);
        dto ??= AlertMapper.FromMessage(msg);

        var severity = msg.Severity;

        var tasks = new List<Task>
        {
            hubContext.Clients.Group(AlertHub.GroupAll)
                .SendAsync("ReceiveAlert", dto, ct)
        };

        if (severity >= 60)
            tasks.Add(hubContext.Clients.Group(AlertHub.GroupMedium).SendAsync("ReceiveAlert", dto, ct));
        if (severity >= 80)
            tasks.Add(hubContext.Clients.Group(AlertHub.GroupHigh).SendAsync("ReceiveAlert", dto, ct));
        if (severity >= 90)
            tasks.Add(hubContext.Clients.Group(AlertHub.GroupCritical).SendAsync("ReceiveAlert", dto, ct));

        await Task.WhenAll(tasks);

        logger.LogInformation(
            "Alert {AlertId} broadcast via SignalR (severity={Severity}, groups={GroupCount})",
            msg.AlertId, severity, tasks.Count);
    }
}
