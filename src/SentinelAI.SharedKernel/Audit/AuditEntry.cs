namespace SentinelAI.SharedKernel.Audit;

public sealed record AuditEntry(
    Guid?   ActorId,
    string  ActorType,
    string  Action,
    string? ResourceType,
    string? ResourceId,
    object? Metadata,
    string? IpAddress
);
