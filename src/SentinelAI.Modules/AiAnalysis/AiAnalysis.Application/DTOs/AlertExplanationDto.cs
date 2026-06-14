namespace AiAnalysis.Application.DTOs;

public sealed record AlertExplanationDto(
    string   Summary,
    string[] NextSteps,
    string   MitreSummary);
