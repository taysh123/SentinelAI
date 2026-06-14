namespace AiAnalysis.Application.DTOs;

/// <summary>
/// The full AI alert-analysis result (Phase 5B). Provider-agnostic — produced by any
/// <c>IAiAnalysisService</c> implementation (mock today; a future user-key-gated Claude/OpenAI
/// provider later) and surfaced unchanged to the frontend AI panel.
/// </summary>
public sealed record AlertExplanationDto(
    string   Summary,
    string   RiskAssessment,
    string   MitreMapping,
    string[] RecommendedActions,
    string[] InvestigationSteps);
