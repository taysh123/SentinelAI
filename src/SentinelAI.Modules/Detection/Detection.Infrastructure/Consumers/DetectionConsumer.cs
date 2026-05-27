using Detection.Application.Orchestrator;
using Detection.Application.Publishers;
using Detection.Domain.ValueObjects;
using MassTransit;
using Microsoft.Extensions.Logging;
using SentinelAI.SharedKernel.Messaging;

namespace Detection.Infrastructure.Consumers;

public sealed class DetectionConsumer(
    IDetectorOrchestrator orchestrator,
    IAlertPublisher alertPublisher,
    ILogger<DetectionConsumer> logger) : IConsumer<EventNormalizedMessage>
{
    public async Task Consume(ConsumeContext<EventNormalizedMessage> context)
    {
        var msg = context.Message;
        var ct  = context.CancellationToken;

        var evt = new EvaluatableEvent(
            msg.AgentId,
            msg.EventType,
            msg.OccurredAt,
            msg.Severity,
            msg.SourceIp,
            msg.SourceUser,
            msg.SourceHost,
            msg.ProcessName,
            msg.DestIp,
            msg.RawDataJson);

        var results = await orchestrator.RunAsync(evt, ct);

        foreach (var result in results)
            await alertPublisher.PublishAsync(result, evt, ct);

        if (results.Count > 0)
            logger.LogInformation(
                "Detection produced {AlertCount} alert(s) for {EventType} from agent {AgentId}",
                results.Count, msg.EventType, msg.AgentId);
    }
}
