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
    DateTimeOffset CreatedAt,
    // Phase 5A: AI enrichment — null when AI mode is OFF or not yet fetched
    string?   AiExplanation = null,
    string[]? AiNextSteps   = null);
