using Detection.Domain.Context;
using Detection.Domain.ValueObjects;

namespace Detection.Domain.Interfaces;

public interface IDetector
{
    string DetectorId { get; }
    bool CanEvaluate(EvaluatableEvent evt);
    Task<DetectionResult?> EvaluateAsync(EvaluatableEvent evt, DetectionContext ctx, CancellationToken ct);
}
