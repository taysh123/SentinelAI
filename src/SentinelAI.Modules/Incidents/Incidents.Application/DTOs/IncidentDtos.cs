namespace Incidents.Application.DTOs;

public sealed record IncidentDto(
    Guid Id,
    string Title,
    string? Description,
    int Severity,
    string Status,
    Guid? AssignedTo,
    string? AssignedToEmail,
    int AlertCount,
    string[] MitreTechniques,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? ResolvedAt);

/// <summary>Minimal alert projection shown on the incident detail page.</summary>
public sealed record IncidentAlertDto(
    Guid Id,
    string Title,
    int Severity,
    string Status,
    string? SourceIp,
    DateTimeOffset CreatedAt);

public sealed record TimelineEntryDto(
    Guid Id,
    Guid? ActorId,
    string ActorType,
    string Action,
    string? Detail,
    DateTimeOffset OccurredAt);

public sealed record IncidentDetailDto(
    IncidentDto Incident,
    IReadOnlyList<IncidentAlertDto> Alerts,
    IReadOnlyList<TimelineEntryDto> Timeline,
    string? RootCause,
    string? ResolutionNotes);

public sealed record IncidentSummaryDto(
    int Open,
    int Investigating,
    int Resolved,
    int Total);

public sealed record IncidentListResult(
    IReadOnlyList<IncidentDto> Items,
    int TotalCount,
    int Page,
    int PageSize)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

// ── Requests ────────────────────────────────────────────────────────────────
public sealed record CreateIncidentRequest(string Title, string? Description, int? Severity, Guid[]? AlertIds);
public sealed record UpdateIncidentStatusRequest(string Status);
public sealed record AssignIncidentRequest(Guid? UserId);
public sealed record AddIncidentNoteRequest(string Text);
public sealed record LinkAlertsRequest(Guid[] AlertIds);
