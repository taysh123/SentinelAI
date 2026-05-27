using Microsoft.EntityFrameworkCore;
using ThreatScoring.Application.Repositories;
using ThreatScoring.Infrastructure.Persistence;

namespace ThreatScoring.Infrastructure.Repositories;

public sealed class ThreatScoreRepository(ThreatScoringDbContext db) : IThreatScoreRepository
{
    public async Task UpdateAlertScoreAsync(Guid alertId, float score, CancellationToken ct) =>
        await db.Alerts
            .Where(a => a.Id == alertId)
            .ExecuteUpdateAsync(
                s => s.SetProperty(a => a.ThreatScore, score)
                      .SetProperty(a => a.UpdatedAt, DateTimeOffset.UtcNow),
                ct);
}
