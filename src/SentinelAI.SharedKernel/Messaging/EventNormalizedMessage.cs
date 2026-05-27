namespace SentinelAI.SharedKernel.Messaging;

public sealed record EventNormalizedMessage(
    Guid EventId,
    Guid AgentId,
    string EventType,
    DateTimeOffset OccurredAt,
    DateTimeOffset IngestedAt,
    int Severity,
    string? SourceIp,
    string? SourceUser,
    string? SourceHost,
    string? ProcessName,
    string? DestIp,
    string RawDataJson,
    string Fingerprint);
