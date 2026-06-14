using AiAnalysis.Application.DTOs;
using AiAnalysis.Application.Services;
using Microsoft.Extensions.Logging;

namespace AiAnalysis.Infrastructure.Services;

/// <summary>
/// Phase 5A mock: returns template-based explanations with no external API calls.
/// Swap for ClaudeAiAnalysisService in Phase 5B.
/// </summary>
internal sealed class MockAiAnalysisService(
    IAiModeService aiMode,
    ILogger<MockAiAnalysisService> logger) : IAiAnalysisService
{
    public async Task<AlertExplanationDto?> ExplainAlertAsync(
        AlertAnalysisContext ctx, CancellationToken ct = default)
    {
        if (!await aiMode.IsEnabledAsync(ct))
            return null;

        logger.LogDebug("[MOCK] AI explanation generated for alert severity={Severity} title={Title}",
            ctx.Severity, ctx.Title);

        var summary    = BuildSummary(ctx);
        var nextSteps  = BuildNextSteps(ctx);
        var mitreSummary = BuildMitreSummary(ctx);

        return new AlertExplanationDto(summary, nextSteps, mitreSummary);
    }

    private static string BuildSummary(AlertAnalysisContext ctx)
    {
        var who   = ctx.SourceUser is not null ? $"by user {ctx.SourceUser}" : "by an unknown actor";
        var from  = ctx.SourceIp   is not null ? $" from {ctx.SourceIp}"     : string.Empty;
        var score = ctx.ThreatScore is not null
            ? $" Threat score: {ctx.ThreatScore:F0}/100."
            : string.Empty;

        return $"{ctx.Title} was detected {who}{from}. {ctx.Description}.{score} " +
               $"Severity is rated {SeverityLabel(ctx.Severity)} ({ctx.Severity}/100) — " +
               "immediate analyst review is recommended.";
    }

    private static string[] BuildNextSteps(AlertAnalysisContext ctx)
    {
        var steps = new List<string>
        {
            $"Acknowledge the alert and assign it to the on-call analyst for triage."
        };

        if (ctx.SourceIp is not null)
            steps.Add($"Block or monitor source IP {ctx.SourceIp} at the perimeter firewall.");

        if (ctx.SourceUser is not null)
            steps.Add($"Review recent activity for user account {ctx.SourceUser} across all systems.");

        if (ctx.MitreTechniques.Length > 0)
            steps.Add($"Cross-reference {string.Join(", ", ctx.MitreTechniques)} in your threat intelligence platform.");

        steps.Add("Preserve forensic evidence: capture memory dumps, logs, and network captures before remediation.");
        steps.Add("After containment, conduct a post-incident review and update detection rules to reduce recurrence.");

        return steps.ToArray();
    }

    private static string BuildMitreSummary(AlertAnalysisContext ctx)
    {
        if (ctx.MitreTechniques.Length == 0)
            return "No MITRE ATT&CK techniques mapped to this alert.";

        return $"Mapped to MITRE ATT&CK: {string.Join(", ", ctx.MitreTechniques)}. " +
               "Review the technique pages for detailed adversary behavior patterns and mitigations.";
    }

    private static string SeverityLabel(int severity) => severity switch
    {
        >= 90 => "critical",
        >= 70 => "high",
        >= 50 => "medium",
        >= 25 => "low",
        _     => "informational"
    };
}
