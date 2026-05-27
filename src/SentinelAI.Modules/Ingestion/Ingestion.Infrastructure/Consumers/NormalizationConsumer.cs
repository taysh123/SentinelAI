using Ingestion.Application.Repositories;
using Ingestion.Domain.Entities;
using Ingestion.Domain.ValueObjects;
using Ingestion.Infrastructure.Messages;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace Ingestion.Infrastructure.Consumers;

public sealed class NormalizationConsumer(
    IEventRepository repository,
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

        logger.LogInformation(
            "Normalized and persisted {EventType} event from agent {AgentId} (batch {BatchId}, fingerprint {Fingerprint})",
            msg.EventType, msg.AgentId, msg.BatchId, normalizedEvent.Fingerprint);
    }
}
