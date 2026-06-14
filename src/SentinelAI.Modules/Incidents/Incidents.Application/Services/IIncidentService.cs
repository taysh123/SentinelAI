using Incidents.Application.DTOs;

namespace Incidents.Application.Services;

public interface IIncidentService
{
    Task<IncidentListResult> ListAsync(int page, int pageSize, string? status, CancellationToken ct = default);
    Task<IncidentSummaryDto> SummaryAsync(CancellationToken ct = default);
    Task<IncidentDetailDto?> GetAsync(Guid id, CancellationToken ct = default);

    Task<IncidentDto> CreateAsync(CreateIncidentRequest request, Guid actorId, CancellationToken ct = default);
    Task<IncidentDto?> ChangeStatusAsync(Guid id, string status, Guid actorId, CancellationToken ct = default);
    Task<IncidentDto?> AssignAsync(Guid id, Guid? userId, Guid actorId, CancellationToken ct = default);
    Task<TimelineEntryDto?> AddNoteAsync(Guid id, string text, Guid actorId, CancellationToken ct = default);
    Task<IncidentDto?> LinkAlertsAsync(Guid id, IReadOnlyCollection<Guid> alertIds, Guid actorId, CancellationToken ct = default);
    Task<IncidentDto?> UnlinkAlertAsync(Guid id, Guid alertId, Guid actorId, CancellationToken ct = default);
}
