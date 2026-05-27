using Detection.Domain.Entities;

namespace Detection.Application.Repositories;

public interface IDetectionRuleRepository
{
    Task<DetectionRule?> GetActiveRuleByIdAsync(Guid id, CancellationToken ct);
}
