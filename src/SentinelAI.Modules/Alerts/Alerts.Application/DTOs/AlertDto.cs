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
    // Phase 5B: AI analysis — all null when AI mode is OFF or not yet fetched.
    // Populated only on single-alert GET, never on the list or realtime stream.
    string?   AiExplanation        = null,
    string?   AiRiskAssessment     = null,
    string?   AiMitreMapping       = null,
    string[]? AiRecommendedActions = null,
    string[]? AiInvestigationSteps = null);
