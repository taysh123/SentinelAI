using Incidents.Application.DTOs;
using Incidents.Application.Repositories;
using Incidents.Domain;
using Incidents.Domain.Entities;
using Incidents.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Incidents.Infrastructure.Repositories;

public sealed class IncidentRepository(IncidentsDbContext db) : IIncidentRepository
{
    public async Task<IncidentListResult> GetPagedAsync(int page, int pageSize, string? status, CancellationToken ct)
    {
        page     = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var q = db.Incidents.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status))
            q = q.Where(i => i.Status == status);

        var total = await q.CountAsync(ct);

        var incidents = await q
            .OrderByDescending(i => i.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var emails = await ResolveEmailsAsync(incidents.Select(i => i.AssignedTo), ct);
        var items  = incidents.Select(i => ToDto(i, Email(emails, i.AssignedTo))).ToList();

        return new IncidentListResult(items, total, page, pageSize);
    }

    public async Task<IncidentSummaryDto> GetSummaryAsync(CancellationToken ct)
    {
        var counts = await db.Incidents.AsNoTracking()
            .GroupBy(i => i.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        int Get(string s) => counts.FirstOrDefault(c => c.Status == s)?.Count ?? 0;

        return new IncidentSummaryDto(
            Get(IncidentStatus.Open),
            Get(IncidentStatus.Investigating),
            Get(IncidentStatus.Resolved),
            counts.Sum(c => c.Count));
    }

    public async Task<IncidentDto?> GetDtoByIdAsync(Guid id, CancellationToken ct)
    {
        var incident = await db.Incidents.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, ct);
        if (incident is null) return null;

        var email = incident.AssignedTo is null ? null
            : await db.UserLookups.AsNoTracking()
                .Where(u => u.Id == incident.AssignedTo)
                .Select(u => u.Email)
                .FirstOrDefaultAsync(ct);

        return ToDto(incident, email);
    }

    public async Task<IncidentDetailDto?> GetDetailAsync(Guid id, CancellationToken ct)
    {
        var incident = await db.Incidents.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, ct);
        if (incident is null) return null;

        var email = incident.AssignedTo is null ? null
            : await db.UserLookups.AsNoTracking()
                .Where(u => u.Id == incident.AssignedTo)
                .Select(u => u.Email)
                .FirstOrDefaultAsync(ct);

        var alerts = await db.AlertLookups.AsNoTracking()
            .Where(a => incident.AlertIds.Contains(a.Id))
            .OrderByDescending(a => a.Severity)
            .Select(a => new IncidentAlertDto(
                a.Id, a.Title, a.Severity, a.Status,
                a.SourceIp == null ? null : a.SourceIp.ToString(), a.CreatedAt))
            .ToListAsync(ct);

        var timeline = await GetTimelineAsync(id, ct);

        return new IncidentDetailDto(
            ToDto(incident, email), alerts, timeline,
            incident.RootCause, incident.ResolutionNotes);
    }

    public Task<Incident?> GetByIdAsync(Guid id, CancellationToken ct) =>
        db.Incidents.FirstOrDefaultAsync(i => i.Id == id, ct);

    public async Task AddAsync(Incident incident, CancellationToken ct) =>
        await db.Incidents.AddAsync(incident, ct);

    public async Task AddTimelineEntryAsync(IncidentTimelineEntry entry, CancellationToken ct) =>
        await db.Timeline.AddAsync(entry, ct);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

    public async Task<int> GetMaxAlertSeverityAsync(IReadOnlyCollection<Guid> alertIds, CancellationToken ct)
    {
        if (alertIds.Count == 0) return 0;
        return await db.AlertLookups.AsNoTracking()
            .Where(a => alertIds.Contains(a.Id))
            .Select(a => (int?)a.Severity)
            .MaxAsync(ct) ?? 0;
    }

    public async Task<string[]> GetAlertMitreAsync(IReadOnlyCollection<Guid> alertIds, CancellationToken ct)
    {
        if (alertIds.Count == 0) return Array.Empty<string>();
        var arrays = await db.AlertLookups.AsNoTracking()
            .Where(a => alertIds.Contains(a.Id))
            .Select(a => a.MitreTechniques)
            .ToListAsync(ct);
        return arrays.SelectMany(a => a).Distinct().ToArray();
    }

    private async Task<IReadOnlyList<TimelineEntryDto>> GetTimelineAsync(Guid incidentId, CancellationToken ct) =>
        await db.Timeline.AsNoTracking()
            .Where(t => t.IncidentId == incidentId)
            .OrderBy(t => t.OccurredAt)
            .Select(t => new TimelineEntryDto(t.Id, t.ActorId, t.ActorType, t.Action, t.Detail, t.OccurredAt))
            .ToListAsync(ct);

    private async Task<Dictionary<Guid, string>> ResolveEmailsAsync(IEnumerable<Guid?> ids, CancellationToken ct)
    {
        var set = ids.Where(i => i.HasValue).Select(i => i!.Value).Distinct().ToList();
        if (set.Count == 0) return new Dictionary<Guid, string>();
        return await db.UserLookups.AsNoTracking()
            .Where(u => set.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Email, ct);
    }

    private static string? Email(Dictionary<Guid, string> emails, Guid? id) =>
        id.HasValue && emails.TryGetValue(id.Value, out var e) ? e : null;

    private static IncidentDto ToDto(Incident i, string? assignedToEmail) =>
        new(i.Id, i.Title, i.Description, i.Severity, i.Status, i.AssignedTo, assignedToEmail,
            i.AlertIds.Length, i.MitreTechniques, i.CreatedAt, i.UpdatedAt, i.ResolvedAt);
}
