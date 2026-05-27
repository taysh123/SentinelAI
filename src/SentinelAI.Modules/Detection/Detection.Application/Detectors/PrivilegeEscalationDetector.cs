using Detection.Domain.Context;
using Detection.Domain.Interfaces;
using Detection.Domain.ValueObjects;

namespace Detection.Application.Detectors;

public sealed class PrivilegeEscalationDetector : IDetector
{
    private static readonly Guid RuleId = Guid.Parse("10000000-0000-0000-0000-000000000004");

    public string DetectorId => "privilege-escalation";

    public bool CanEvaluate(EvaluatableEvent evt) =>
        evt.EventType == "privilege_escalation";

    public Task<DetectionResult?> EvaluateAsync(
        EvaluatableEvent evt, DetectionContext ctx, CancellationToken ct)
    {
        return Task.FromResult<DetectionResult?>(new DetectionResult(
            RuleId,
            "Privilege Escalation",
            "atomic",
            $"Privilege escalation detected on agent {evt.AgentId}",
            $"A privilege escalation event was reported by agent {evt.AgentId}" +
                (evt.ProcessName is not null ? $" (process: {evt.ProcessName})" : string.Empty) + ".",
            80,
            ["T1548"],
            0.05f));
    }
}
