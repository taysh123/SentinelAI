namespace AiAnalysis.Application.DTOs;

public sealed record AlertAnalysisContext(
    string   Title,
    string   Description,
    int      Severity,
    string[] MitreTechniques,
    string?  SourceIp,
    string?  SourceUser,
    float?   ThreatScore);
