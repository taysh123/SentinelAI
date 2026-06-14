using AiAnalysis.Application.DTOs;
using AiAnalysis.Application.Services;
using Alerts.Application.Queries;
using Alerts.Application.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SentinelAI.SharedKernel.Security;

namespace SentinelAI.Api.Controllers.Alerts;

[ApiController]
[Route("api/v1/alerts")]
[Authorize(Policy = PolicyNames.RequireViewer)]
public sealed class AlertsController(
    IAlertReadRepository alertRepository,
    IAiAnalysisService   aiAnalysis) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAlerts(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] string? status = null,
        [FromQuery] int? minSeverity = null,
        [FromQuery] Guid? agentId = null,
        CancellationToken ct = default)
    {
        var query  = new AlertQuery(page, pageSize, status, minSeverity, agentId);
        var result = await alertRepository.GetPagedAsync(query, ct);
        return Ok(result);
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(CancellationToken ct)
    {
        var summary = await alertRepository.GetSummaryAsync(ct);
        return Ok(summary);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetAlert(Guid id, CancellationToken ct)
    {
        var alert = await alertRepository.GetByIdAsync(id, ct);
        if (alert is null) return NotFound();

        // AI enrichment is on-demand (only on single-alert fetch, never on list/stream).
        // Returns null when AI mode is OFF — no error surfaces to the client.
        var ctx = new AlertAnalysisContext(
            alert.Title,
            alert.Description,
            alert.Severity,
            alert.MitreTechniques,
            alert.SourceIp,
            alert.SourceUser,
            alert.ThreatScore,
            alert.DeduplicatedCount);

        var explanation = await aiAnalysis.ExplainAlertAsync(ctx, ct);

        var enriched = alert with
        {
            AiExplanation        = explanation?.Summary,
            AiRiskAssessment     = explanation?.RiskAssessment,
            AiMitreMapping       = explanation?.MitreMapping,
            AiRecommendedActions = explanation?.RecommendedActions,
            AiInvestigationSteps = explanation?.InvestigationSteps,
        };

        return Ok(enriched);
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = PolicyNames.RequireAnalyst)]
    public async Task<IActionResult> UpdateStatus(
        Guid id,
        [FromBody] UpdateAlertStatusRequest request,
        CancellationToken ct)
    {
        await alertRepository.UpdateStatusAsync(id, request.Status, ct);
        return NoContent();
    }
}

public sealed record UpdateAlertStatusRequest(string Status);
