namespace Detection.Domain.ValueObjects;

public sealed record DetectionResult(
    Guid RuleId,
    string RuleName,
    string AlertType,
    string Title,
    string Description,
    int Severity,
    string[] MitreTechniques,
    float FalsePositiveRate,
    string? Enrichment = null);
