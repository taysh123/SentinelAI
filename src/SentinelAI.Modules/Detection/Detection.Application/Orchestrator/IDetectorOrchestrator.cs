using Detection.Domain.ValueObjects;

namespace Detection.Application.Orchestrator;

public interface IDetectorOrchestrator
{
    Task<IReadOnlyList<DetectionResult>> RunAsync(EvaluatableEvent evt, CancellationToken ct);
}
