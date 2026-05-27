using Ingestion.Application.Publishers;
using Ingestion.Domain.ValueObjects;
using Ingestion.Infrastructure.Messages;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace Ingestion.Infrastructure.Messaging;

internal sealed class RabbitMqEventPublisher(
    IBus bus,
    ILogger<RabbitMqEventPublisher> logger) : IEventPublisher
{
    public async Task PublishAsync(
        Guid batchId,
        Guid agentId,
        int  eventIndex,
        RawEvent rawEvent,
        CancellationToken ct = default)
    {
        var message = new RawEventMessage(
            batchId,
            agentId,
            eventIndex,
            rawEvent.EventType,
            rawEvent.OccurredAt,
            rawEvent.Severity,
            rawEvent.RawDataJson,
            rawEvent.SourceIp,
            rawEvent.SourceUser,
            rawEvent.SourceHost,
            rawEvent.ProcessName,
            rawEvent.DestIp);

        await bus.Publish(message, ct);

        logger.LogDebug(
            "Published {EventType} event[{Index}] from agent {AgentId} (batch {BatchId})",
            rawEvent.EventType, eventIndex, agentId, batchId);
    }
}
