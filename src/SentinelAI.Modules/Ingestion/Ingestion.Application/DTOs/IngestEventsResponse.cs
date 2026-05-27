namespace Ingestion.Application.DTOs;

public sealed record IngestEventsResponse(
    Guid                    BatchId,
    int                     Accepted,
    int                     Rejected,
    IReadOnlyList<EventError> Errors);

public sealed record EventError(int Index, string Reason);
