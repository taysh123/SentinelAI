namespace ThreatScoring.Application.Repositories;

public interface IThreatScoreRepository
{
    Task UpdateAlertScoreAsync(Guid alertId, float score, CancellationToken ct);
}
