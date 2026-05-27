using FluentValidation;
using Ingestion.Application.DTOs;
using Ingestion.Application.Publishers;
using Ingestion.Domain.ValueObjects;
using Microsoft.Extensions.Logging;

namespace Ingestion.Application.Services;

internal sealed class IngestionService(
    IEventPublisher publisher,
    IValidator<IngestEventsRequest> validator,
    ILogger<IngestionService> logger) : IIngestionService
{
    public async Task<IngestEventsResponse> IngestAsync(
        Guid agentId,
        IReadOnlyList<IngestEventsRequest> events,
        CancellationToken ct = default)
    {
        var batchId  = Guid.NewGuid();
        var accepted = 0;
        var errors   = new List<EventError>();

        for (var i = 0; i < events.Count; i++)
        {
            var req    = events[i];
            var result = await validator.ValidateAsync(req, ct);

            if (!result.IsValid)
            {
                var reason = string.Join("; ", result.Errors.Select(e => e.ErrorMessage));
                errors.Add(new EventError(i, reason));
                logger.LogDebug("Event[{Index}] in batch {BatchId} rejected: {Reason}", i, batchId, reason);
                continue;
            }

            var rawDataJson = req.RawData.ValueKind == System.Text.Json.JsonValueKind.Undefined
                ? "{}"
                : req.RawData.GetRawText();

            var rawEvent = new RawEvent(
                req.EventType,
                req.OccurredAt,
                req.Severity,
                rawDataJson,
                req.SourceIp,
                req.SourceUser,
                req.SourceHost,
                req.ProcessName,
                req.DestIp);

            await publisher.PublishAsync(batchId, agentId, i, rawEvent, ct);
            accepted++;
        }

        logger.LogInformation(
            "Batch {BatchId} from agent {AgentId}: {Accepted} accepted, {Rejected} rejected",
            batchId, agentId, accepted, errors.Count);

        return new IngestEventsResponse(batchId, accepted, errors.Count, errors);
    }
}
