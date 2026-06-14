using AiAnalysis.Application.DTOs;
using AiAnalysis.Application.Services;
using Microsoft.Extensions.Logging;

namespace AiAnalysis.Infrastructure.Services;

/// <summary>
/// Phase 5B mock provider: deterministic, template-based 5-section analysis with no external
/// API calls, no API key, and zero cost. This is the default and only shipped provider.
/// A future user-key-gated provider can replace it via the <c>AiAnalysis:Provider</c> switch in
/// <see cref="ServiceExtensions"/> without any change to callers or the frontend.
/// </summary>
internal sealed class MockAiAnalysisService(
    IAiModeService aiMode,
    ILogger<MockAiAnalysisService> logger) : IAiAnalysisService
{
    public async Task<AlertExplanationDto?> ExplainAlertAsync(
        AlertAnalysisContext ctx, CancellationToken ct = default)
    {
        // Server-side guard is authoritative: no analysis when AI mode is OFF.
        if (!await aiMode.IsEnabledAsync(ct))
            return null;

        logger.LogDebug("[MOCK] AI analysis generated for alert severity={Severity} title={Title}",
            ctx.Severity, ctx.Title);

        return new AlertExplanationDto(
            Summary:            BuildSummary(ctx),
            RiskAssessment:     BuildRiskAssessment(ctx),
            MitreMapping:       BuildMitreMapping(ctx),
            RecommendedActions: BuildRecommendedActions(ctx),
            InvestigationSteps: BuildInvestigationSteps(ctx));
    }

    private static string BuildSummary(AlertAnalysisContext ctx)
    {
        var who   = ctx.SourceUser is not null ? $"by user {ctx.SourceUser}" : "by an unknown actor";
        var from  = ctx.SourceIp   is not null ? $" originating from {ctx.SourceIp}" : string.Empty;

        return $"{ctx.Title} was detected {who}{from}. {ctx.Description}. " +
               $"This activity is consistent with {CategoryHint(ctx)} and warrants analyst review " +
               $"at {SeverityLabel(ctx.Severity)} priority.";
    }

    private static string BuildRiskAssessment(AlertAnalysisContext ctx)
    {
        var severity = SeverityLabel(ctx.Severity);
        var score    = ctx.ThreatScore is > 0
            ? $" The composite threat score is {ctx.ThreatScore:F0}/100, factoring in detector confidence and asset context."
            : string.Empty;

        var likelihood = ctx.DeduplicatedCount > 1
            ? $"The pattern has recurred {ctx.DeduplicatedCount} times, suggesting sustained or automated activity rather than a one-off."
            : "This is currently a single observed occurrence.";

        var impact = ctx.Severity switch
        {
            >= 90 => "Potential impact is severe: credential compromise, lateral movement, or data exfiltration may already be underway.",
            >= 70 => "Potential impact is high: an attacker could escalate access or establish persistence if left unaddressed.",
            >= 50 => "Potential impact is moderate: the activity may be reconnaissance or an early-stage intrusion attempt.",
            >= 25 => "Potential impact is low but non-trivial: monitor for correlation with higher-severity signals.",
            _     => "Potential impact is informational: likely benign, retained for baseline and correlation."
        };

        return $"Severity is rated {severity} ({ctx.Severity}/100).{score} {likelihood} {impact}";
    }

    private static string BuildMitreMapping(AlertAnalysisContext ctx)
    {
        if (ctx.MitreTechniques.Length == 0)
            return "No MITRE ATT&CK techniques are mapped to this alert. Consider tagging it once the " +
                   "adversary behaviour is confirmed during triage.";

        return $"Mapped to MITRE ATT&CK technique(s) {string.Join(", ", ctx.MitreTechniques)}. " +
               "Review the corresponding technique pages for documented adversary procedures, detection " +
               "coverage, and recommended mitigations, then confirm which sub-techniques apply here.";
    }

    private static string[] BuildRecommendedActions(AlertAnalysisContext ctx)
    {
        var actions = new List<string>
        {
            "Acknowledge the alert and assign it to the on-call analyst for triage."
        };

        if (ctx.SourceIp is not null)
            actions.Add($"Contain source IP {ctx.SourceIp}: block or rate-limit it at the perimeter firewall pending investigation.");

        if (ctx.SourceUser is not null)
            actions.Add($"Protect user account {ctx.SourceUser}: force a credential reset and review active sessions/tokens.");

        if (ctx.Severity >= 70)
            actions.Add("Isolate the affected host from the network to prevent lateral movement while preserving it for forensics.");

        actions.Add("Preserve forensic evidence before remediation: capture memory, disk, and network artefacts.");
        actions.Add("After containment, run a post-incident review and tune the triggering detection rule to reduce recurrence.");

        return actions.ToArray();
    }

    private static string[] BuildInvestigationSteps(AlertAnalysisContext ctx)
    {
        var steps = new List<string>
        {
            "Open the alert detail and confirm the triggering events are not a known false positive or sanctioned activity."
        };

        if (ctx.SourceIp is not null)
            steps.Add($"Pivot on source IP {ctx.SourceIp}: enumerate all events from this address in the last 24h and check reputation/geolocation.");

        if (ctx.SourceUser is not null)
            steps.Add($"Build a timeline for {ctx.SourceUser}: authentications, privilege changes, and resource access across all monitored hosts.");

        if (ctx.MitreTechniques.Length > 0)
            steps.Add($"Hunt for adjacent techniques: look for activity that commonly chains with {string.Join(", ", ctx.MitreTechniques)} (e.g. follow-on execution or persistence).");

        steps.Add("Scope the blast radius: identify other hosts, accounts, or assets exhibiting the same indicators.");
        steps.Add("Determine root cause and decide whether to escalate this alert into a formal incident.");

        return steps.ToArray();
    }

    private static string CategoryHint(AlertAnalysisContext ctx) => ctx.Severity switch
    {
        >= 90 => "an active, high-confidence intrusion",
        >= 70 => "a serious attack technique",
        >= 50 => "suspicious or anomalous behaviour",
        _     => "low-level anomalous activity"
    };

    private static string SeverityLabel(int severity) => severity switch
    {
        >= 90 => "critical",
        >= 70 => "high",
        >= 50 => "medium",
        >= 25 => "low",
        _     => "informational"
    };
}
