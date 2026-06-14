namespace AiAnalysis.Application.DTOs;

/// <summary>
/// Provider-agnostic input for alert analysis. Built by the API from a persisted alert and
/// passed to <c>IAiAnalysisService</c>. Carries only the fields a provider needs — never a
/// cross-context domain entity.
/// </summary>
public sealed record AlertAnalysisContext(
    string   Title,
    string   Description,
    int      Severity,
    string[] MitreTechniques,
    string?  SourceIp,
    string?  SourceUser,
    float?   ThreatScore,
    int      DeduplicatedCount = 1);
