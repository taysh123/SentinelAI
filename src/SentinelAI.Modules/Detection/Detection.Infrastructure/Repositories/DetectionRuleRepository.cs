using Detection.Application.Repositories;
using Detection.Domain.Entities;
using Detection.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Detection.Infrastructure.Repositories;

public sealed class DetectionRuleRepository(DetectionDbContext db) : IDetectionRuleRepository
{
    public Task<DetectionRule?> GetActiveRuleByIdAsync(Guid id, CancellationToken ct) =>
        db.DetectionRules
          .Where(r => r.Id == id && r.Status == "active")
          .FirstOrDefaultAsync(ct);
}
