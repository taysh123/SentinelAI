using Ingestion.Domain.ValueObjects;

namespace Ingestion.Application.Publishers;

public interface IEventPublisher
{
    Task PublishAsync(
        Guid batchId,
        Guid agentId,
        int  eventIndex,
        RawEvent rawEvent,
        CancellationToken ct = default);
}
