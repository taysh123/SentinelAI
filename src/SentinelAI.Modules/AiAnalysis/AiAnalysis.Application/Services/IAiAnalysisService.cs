using AiAnalysis.Application.DTOs;

namespace AiAnalysis.Application.Services;

public interface IAiAnalysisService
{
    /// <summary>
    /// Returns null when AI mode is OFF or enrichment is unavailable.
    /// Never throws — always degrades gracefully.
    /// </summary>
    Task<AlertExplanationDto?> ExplainAlertAsync(AlertAnalysisContext ctx, CancellationToken ct = default);
}
