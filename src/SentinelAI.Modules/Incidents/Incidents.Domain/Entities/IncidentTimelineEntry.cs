namespace Incidents.Domain.Entities;

/// <summary>
/// An append-only audit/timeline entry for an incident (creation, status change, assignment,
/// alert link/unlink, and analyst notes). EF-mapped to the existing `incident_timeline` table.
/// </summary>
public sealed class IncidentTimelineEntry
{
    public Guid Id { get; private set; }
    public Guid IncidentId { get; private set; }
    public Guid? ActorId { get; private set; }
    public string ActorType { get; private set; } = "system";   // 'user' | 'system'
    public string Action { get; private set; } = default!;
    public string? Detail { get; private set; }                  // JSON string -> jsonb
    public DateTimeOffset OccurredAt { get; private set; }

    private IncidentTimelineEntry() { }

    public static IncidentTimelineEntry Create(
        Guid incidentId,
        Guid? actorId,
        string actorType,
        string action,
        string? detailJson = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);

        return new IncidentTimelineEntry
        {
            Id         = Guid.NewGuid(),
            IncidentId = incidentId,
            ActorId    = actorId,
            ActorType  = string.IsNullOrWhiteSpace(actorType) ? "system" : actorType,
            Action     = action,
            Detail     = detailJson,
            OccurredAt = DateTimeOffset.UtcNow,
        };
    }
}
