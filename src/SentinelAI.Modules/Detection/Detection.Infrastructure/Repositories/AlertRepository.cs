using Detection.Application.Repositories;
using Detection.Infrastructure.Persistence;
using StackExchange.Redis;

namespace Detection.Infrastructure.Repositories;

public sealed class AlertRepository(
    DetectionDbContext db,
    IConnectionMultiplexer redis) : IAlertRepository
{
    private readonly IDatabase _cache = redis.GetDatabase();

    public async Task SaveAsync(NewAlertData data, CancellationToken ct)
    {
        System.Net.IPAddress.TryParse(data.SourceIp, out var sourceIp);

        var entity = new AlertRecord
        {
            Id               = data.Id,
            RuleId           = data.RuleId,
            AgentId          = data.AgentId,
            AlertType        = data.AlertType,
            Title            = data.Title,
            Description      = data.Description,
            Severity         = data.Severity,
            MitreTechniques  = data.MitreTechniques,
            Fingerprint      = data.Fingerprint,
            SourceIp         = sourceIp,
            SourceUser       = data.SourceUser,
            CreatedAt        = data.CreatedAt,
            UpdatedAt        = data.CreatedAt,
        };

        db.Alerts.Add(entity);
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> DedupExistsAsync(string fingerprint, CancellationToken ct) =>
        await _cache.KeyExistsAsync($"alert:dedup:{fingerprint}");

    public async Task SetDedupAsync(string fingerprint, CancellationToken ct) =>
        await _cache.StringSetAsync(
            $"alert:dedup:{fingerprint}",
            string.Empty,
            TimeSpan.FromSeconds(300),
            When.NotExists);
}
