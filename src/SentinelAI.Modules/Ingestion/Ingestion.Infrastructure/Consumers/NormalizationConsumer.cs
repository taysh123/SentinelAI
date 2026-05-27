using Ingestion.Application.Repositories;
using Ingestion.Domain.Entities;
using Ingestion.Domain.ValueObjects;
using Ingestion.Infrastructure.Messages;
using MassTransit;
using Microsoft.Extensions.Logging;
using SentinelAI.SharedKernel.Messaging;

namespace Ingestion.Infrastructure.Consumers;

public sealed class NormalizationConsumer(
    IEventRepository repository,
    IBus bus,
    ILogger<NormalizationConsumer> logger) : IConsumer<RawEventMessage>
{
    public async Task Consume(ConsumeContext<RawEventMessage> context)
    {
        var msg = context.Message;
        var ct  = context.CancellationToken;

        var rawEvent = new RawEvent(
            msg.EventType,
            msg.OccurredAt,
            msg.Severity,
            msg.RawDataJson,
            msg.SourceIp,
            msg.SourceUser,
            msg.SourceHost,
            msg.ProcessName,
            msg.DestIp);

        var normalizedEvent = NormalizedEvent.Create(msg.AgentId, rawEvent);

        await repository.SaveAsync(normalizedEvent, ct);

        await bus.Publish(new EventNormalizedMessage(
            normalizedEvent.Id,
            normalizedEvent.AgentId,
            normalizedEvent.EventType,
            normalizedEvent.OccurredAt,
            normalizedEvent.IngestedAt,
            normalizedEvent.Severity,
            normalizedEvent.SourceIp?.ToString(),
            normalizedEvent.SourceUser,
            normalizedEvent.SourceHost,
            normalizedEvent.ProcessName,
            normalizedEvent.DestIp?.ToString(),
            normalizedEvent.RawData,
            normalizedEvent.Fingerprint), ct);

        logger.LogInformation(
            "Normalized and persisted {EventType} event from agent {AgentId} (batch {BatchId}, fingerprint {Fingerprint})",
            msg.EventType, msg.AgentId, msg.BatchId, normalizedEvent.Fingerprint);
    }
}
