using Detection.Domain.Context;
using Detection.Domain.Interfaces;
using Detection.Domain.ValueObjects;
using Microsoft.Extensions.Logging;

namespace Detection.Application.Orchestrator;

public sealed class DetectorOrchestrator(
    IEnumerable<IDetector> detectors,
    IWindowStateStore windowStore,
    ILogger<DetectorOrchestrator> logger) : IDetectorOrchestrator
{
    public async Task<IReadOnlyList<DetectionResult>> RunAsync(
        EvaluatableEvent evt, CancellationToken ct)
    {
        var ctx     = new DetectionContext(windowStore);
        var results = new List<DetectionResult>();

        foreach (var detector in detectors)
        {
            if (!detector.CanEvaluate(evt))
                continue;

            try
            {
                var result = await detector.EvaluateAsync(evt, ctx, ct);
                if (result is not null)
                    results.Add(result);
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Detector {DetectorId} threw an exception for event {EventType} from agent {AgentId}",
                    detector.DetectorId, evt.EventType, evt.AgentId);
            }
        }

        return results;
    }
}
