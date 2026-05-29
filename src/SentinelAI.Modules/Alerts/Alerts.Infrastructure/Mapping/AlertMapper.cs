using Alerts.Application.DTOs;
using Alerts.Infrastructure.Persistence;
using SentinelAI.SharedKernel.Messaging;

namespace Alerts.Infrastructure.Mapping;

internal static class AlertMapper
{
    internal static AlertDto ToDto(AlertReadRecord r) => new(
        r.Id,
        r.RuleId,
        null,
        r.AgentId,
        r.AlertType,
        r.Title,
        r.Description,
        r.Severity,
        r.ThreatScore,
        r.MitreTechniques,
        r.Status,
        r.Fingerprint,
        r.DeduplicatedCount,
        r.SourceIp?.ToString(),
        r.SourceUser,
        r.CreatedAt);

    internal static AlertDto FromMessage(AlertGeneratedMessage msg) => new(
        msg.AlertId,
        msg.RuleId,
        null,
        msg.AgentId,
        "atomic",
        $"Alert from rule {msg.RuleId}",
        string.Empty,
        msg.Severity,
        null,
        msg.MitreTechniques,
        "new",
        string.Empty,
        1,
        null,
        null,
        msg.Timestamp);
}
