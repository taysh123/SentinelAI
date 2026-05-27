namespace Detection.Domain.ValueObjects;

public sealed record EvaluatableEvent(
    Guid AgentId,
    string EventType,
    DateTimeOffset OccurredAt,
    int Severity,
    string? SourceIp,
    string? SourceUser,
    string? SourceHost,
    string? ProcessName,
    string? DestIp,
    string RawDataJson);
