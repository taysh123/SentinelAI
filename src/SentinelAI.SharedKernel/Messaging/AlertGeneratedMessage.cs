namespace SentinelAI.SharedKernel.Messaging;

public sealed record AlertGeneratedMessage(
    Guid AlertId,
    Guid? RuleId,
    Guid AgentId,
    int Severity,
    string[] MitreTechniques,
    float FalsePositiveRate,
    DateTimeOffset Timestamp);
