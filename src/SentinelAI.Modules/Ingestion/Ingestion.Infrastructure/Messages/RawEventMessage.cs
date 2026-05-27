namespace Ingestion.Infrastructure.Messages;

public sealed record RawEventMessage(
    Guid           BatchId,
    Guid           AgentId,
    int            EventIndex,
    string         EventType,
    DateTimeOffset OccurredAt,
    int            Severity,
    string         RawDataJson,
    string?        SourceIp,
    string?        SourceUser,
    string?        SourceHost,
    string?        ProcessName,
    string?        DestIp
);
