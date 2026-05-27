namespace Alerts.Application.DTOs;

public sealed record AlertDto(
    Guid Id,
    Guid? RuleId,
    string? RuleName,
    Guid AgentId,
    string AlertType,
    string Title,
    string Description,
    int Severity,
    float? ThreatScore,
    string[] MitreTechniques,
    string Status,
    string Fingerprint,
    int DeduplicatedCount,
    string? SourceIp,
    string? SourceUser,
    DateTimeOffset CreatedAt);
