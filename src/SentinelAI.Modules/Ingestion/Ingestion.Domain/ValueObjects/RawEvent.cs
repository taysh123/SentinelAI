namespace Ingestion.Domain.ValueObjects;

public sealed record RawEvent(
    string EventType,
    DateTimeOffset OccurredAt,
    int Severity,
    string RawDataJson,
    string? SourceIp    = null,
    string? SourceUser  = null,
    string? SourceHost  = null,
    string? ProcessName = null,
    string? DestIp      = null
);
