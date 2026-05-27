using Alerts.Application.DTOs;
using Alerts.Application.Queries;
using Alerts.Application.Repositories;
using Alerts.Infrastructure.Mapping;
using Alerts.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Alerts.Infrastructure.Repositories;

public sealed class AlertReadRepository(AlertsReadDbContext db) : IAlertReadRepository
{
    public async Task<PagedResult<AlertDto>> GetPagedAsync(AlertQuery query, CancellationToken ct)
    {
        var q = db.Alerts.AsNoTracking();

        if (!string.IsNullOrEmpty(query.Status))
            q = q.Where(a => a.Status == query.Status);

        if (query.MinSeverity.HasValue)
            q = q.Where(a => a.Severity >= query.MinSeverity.Value);

        if (query.AgentId.HasValue)
            q = q.Where(a => a.AgentId == query.AgentId.Value);

        var total = await q.CountAsync(ct);

        var items = await q
            .OrderByDescending(a => a.CreatedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(a => AlertMapper.ToDto(a))
            .ToListAsync(ct);

        return new PagedResult<AlertDto>(items, total, query.Page, query.PageSize);
    }

    public async Task<AlertStatusCounts> GetSummaryAsync(CancellationToken ct)
    {
        var counts = await db.Alerts
            .AsNoTracking()
            .GroupBy(a => a.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        int Get(string s) => counts.FirstOrDefault(c => c.Status == s)?.Count ?? 0;

        return new AlertStatusCounts(
            Get("new"),
            Get("acknowledged"),
            Get("investigating"),
            Get("closed"),
            counts.Sum(c => c.Count));
    }

    public async Task UpdateStatusAsync(Guid id, string status, CancellationToken ct)
    {
        await db.Alerts
            .Where(a => a.Id == id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(a => a.Status, status)
                .SetProperty(a => a.UpdatedAt, DateTimeOffset.UtcNow),
                ct);
    }

    public async Task<AlertDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var record = await db.Alerts.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id, ct);
        return record is null ? null : AlertMapper.ToDto(record);
    }
}
