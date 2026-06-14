using System.Text.Json;
using Incidents.Application.DTOs;
using Incidents.Application.Repositories;
using Incidents.Domain;
using Incidents.Domain.Entities;
using SentinelAI.SharedKernel.Audit;

namespace Incidents.Application.Services;

/// <summary>
/// Orchestrates incident mutations: persist the change, append a timeline entry, write an audit
/// record, and broadcast the update over SignalR. Mirrors AuthService's application-layer style.
/// </summary>
public sealed class IncidentService(
    IIncidentRepository repository,
    IIncidentBroadcaster broadcaster,
    IAuditLog auditLog) : IIncidentService
{
    public Task<IncidentListResult> ListAsync(int page, int pageSize, string? status, CancellationToken ct = default) =>
        repository.GetPagedAsync(page, pageSize, status, ct);

    public Task<IncidentSummaryDto> SummaryAsync(CancellationToken ct = default) =>
        repository.GetSummaryAsync(ct);

    public Task<IncidentDetailDto?> GetAsync(Guid id, CancellationToken ct = default) =>
        repository.GetDetailAsync(id, ct);

    public async Task<IncidentDto> CreateAsync(CreateIncidentRequest request, Guid actorId, CancellationToken ct = default)
    {
        var alertIds = (request.AlertIds ?? Array.Empty<Guid>()).Distinct().ToArray();

        var severity = request.Severity ?? 0;
        string[] mitre = Array.Empty<string>();
        if (alertIds.Length > 0)
        {
            severity = Math.Max(severity, await repository.GetMaxAlertSeverityAsync(alertIds, ct));
            mitre    = await repository.GetAlertMitreAsync(alertIds, ct);
        }

        var incident = Incident.Create(request.Title, request.Description, severity, alertIds, mitre);
        await repository.AddAsync(incident, ct);
        await repository.AddTimelineEntryAsync(IncidentTimelineEntry.Create(
            incident.Id, actorId, "user", "created",
            Json(new { title = incident.Title, alertCount = alertIds.Length })), ct);
        await repository.SaveChangesAsync(ct);

        await auditLog.WriteAsync(new AuditEntry(
            actorId, "user", "incident_created", "incident", incident.Id.ToString(),
            new { incident.Title, alertCount = alertIds.Length }, null), ct);

        var dto = await repository.GetDtoByIdAsync(incident.Id, ct) ?? throw new InvalidOperationException("Incident not found after creation.");
        await broadcaster.IncidentCreatedAsync(dto, ct);
        return dto;
    }

    public async Task<IncidentDto?> ChangeStatusAsync(Guid id, string status, Guid actorId, CancellationToken ct = default)
    {
        if (!IncidentStatus.IsValid(status))
            throw new ArgumentException($"Invalid incident status '{status}'.", nameof(status));

        var incident = await repository.GetByIdAsync(id, ct);
        if (incident is null) return null;

        var from = incident.Status;
        incident.ChangeStatus(status);
        await repository.AddTimelineEntryAsync(IncidentTimelineEntry.Create(
            id, actorId, "user", "status_changed", Json(new { from, to = status })), ct);
        await repository.SaveChangesAsync(ct);

        await auditLog.WriteAsync(new AuditEntry(
            actorId, "user", "incident_status_changed", "incident", id.ToString(),
            new { from, to = status }, null), ct);

        return await BroadcastUpdatedAsync(id, ct);
    }

    public async Task<IncidentDto?> AssignAsync(Guid id, Guid? userId, Guid actorId, CancellationToken ct = default)
    {
        var incident = await repository.GetByIdAsync(id, ct);
        if (incident is null) return null;

        incident.Assign(userId);
        await repository.AddTimelineEntryAsync(IncidentTimelineEntry.Create(
            id, actorId, "user", userId is null ? "unassigned" : "assigned", Json(new { userId })), ct);
        await repository.SaveChangesAsync(ct);

        return await BroadcastUpdatedAsync(id, ct);
    }

    public async Task<TimelineEntryDto?> AddNoteAsync(Guid id, string text, Guid actorId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("Note text is required.", nameof(text));

        var incident = await repository.GetByIdAsync(id, ct);
        if (incident is null) return null;

        var entry = IncidentTimelineEntry.Create(id, actorId, "user", "note", Json(new { text = text.Trim() }));
        await repository.AddTimelineEntryAsync(entry, ct);
        await repository.SaveChangesAsync(ct);

        // Notify clients so an open detail view refreshes the timeline.
        await BroadcastUpdatedAsync(id, ct);

        return new TimelineEntryDto(entry.Id, entry.ActorId, entry.ActorType, entry.Action, entry.Detail, entry.OccurredAt);
    }

    public async Task<IncidentDto?> LinkAlertsAsync(Guid id, IReadOnlyCollection<Guid> alertIds, Guid actorId, CancellationToken ct = default)
    {
        var incident = await repository.GetByIdAsync(id, ct);
        if (incident is null) return null;

        incident.LinkAlerts(alertIds);
        await ResyncFromAlertsAsync(incident, ct);
        await repository.AddTimelineEntryAsync(IncidentTimelineEntry.Create(
            id, actorId, "user", "alerts_linked", Json(new { alertIds })), ct);
        await repository.SaveChangesAsync(ct);

        return await BroadcastUpdatedAsync(id, ct);
    }

    public async Task<IncidentDto?> UnlinkAlertAsync(Guid id, Guid alertId, Guid actorId, CancellationToken ct = default)
    {
        var incident = await repository.GetByIdAsync(id, ct);
        if (incident is null) return null;

        incident.UnlinkAlert(alertId);
        await ResyncFromAlertsAsync(incident, ct);
        await repository.AddTimelineEntryAsync(IncidentTimelineEntry.Create(
            id, actorId, "user", "alert_unlinked", Json(new { alertId })), ct);
        await repository.SaveChangesAsync(ct);

        return await BroadcastUpdatedAsync(id, ct);
    }

    private async Task ResyncFromAlertsAsync(Incident incident, CancellationToken ct)
    {
        if (incident.AlertIds.Length == 0)
        {
            incident.SyncFromAlerts(incident.Severity, Array.Empty<string>());
            return;
        }
        var maxSeverity = await repository.GetMaxAlertSeverityAsync(incident.AlertIds, ct);
        var mitre       = await repository.GetAlertMitreAsync(incident.AlertIds, ct);
        incident.SyncFromAlerts(maxSeverity, mitre);
    }

    private async Task<IncidentDto?> BroadcastUpdatedAsync(Guid id, CancellationToken ct)
    {
        var dto = await repository.GetDtoByIdAsync(id, ct);
        if (dto is not null)
            await broadcaster.IncidentUpdatedAsync(dto, ct);
        return dto;
    }

    private static string Json(object value) => JsonSerializer.Serialize(value);
}
