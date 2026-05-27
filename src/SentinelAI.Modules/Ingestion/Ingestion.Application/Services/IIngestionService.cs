using Ingestion.Application.DTOs;

namespace Ingestion.Application.Services;

public interface IIngestionService
{
    Task<IngestEventsResponse> IngestAsync(
        Guid agentId,
        IReadOnlyList<IngestEventsRequest> events,
        CancellationToken ct = default);
}
