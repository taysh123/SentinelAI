using Detection.Domain.ValueObjects;

namespace Detection.Application.Publishers;

public interface IAlertPublisher
{
    Task PublishAsync(DetectionResult result, EvaluatableEvent evt, CancellationToken ct);
}
