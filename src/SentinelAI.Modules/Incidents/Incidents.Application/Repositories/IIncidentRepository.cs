using Incidents.Application.DTOs;
using Incidents.Domain.Entities;

namespace Incidents.Application.Repositories;

public interface IIncidentRepository
{
    Task<IncidentListResult> GetPagedAsync(int page, int pageSize, string? status, CancellationToken ct);
    Task<IncidentSummaryDto> GetSummaryAsync(CancellationToken ct);

    /// <summary>Projected DTO (with assignee email + alert count) — used for responses/broadcasts.</summary>
    Task<IncidentDto?> GetDtoByIdAsync(Guid id, CancellationToken ct);

    /// <summary>Full detail including linked alert summaries and the timeline.</summary>
    Task<IncidentDetailDto?> GetDetailAsync(Guid id, CancellationToken ct);

    /// <summary>Tracked entity for mutation.</summary>
    Task<Incident?> GetByIdAsync(Guid id, CancellationToken ct);

    Task AddAsync(Incident incident, CancellationToken ct);
    Task AddTimelineEntryAsync(IncidentTimelineEntry entry, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);

    /// <summary>Highest severity among the given alerts (0 when none) — used to set incident severity.</summary>
    Task<int> GetMaxAlertSeverityAsync(IReadOnlyCollection<Guid> alertIds, CancellationToken ct);

    /// <summary>MITRE techniques aggregated across the given alerts.</summary>
    Task<string[]> GetAlertMitreAsync(IReadOnlyCollection<Guid> alertIds, CancellationToken ct);
}
