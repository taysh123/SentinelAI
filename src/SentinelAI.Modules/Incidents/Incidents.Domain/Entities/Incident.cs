namespace Incidents.Domain.Entities;

/// <summary>
/// An incident groups related alerts and is worked through a lifecycle (open → investigating →
/// resolved). EF-mapped to the existing `incidents` table.
/// </summary>
public sealed class Incident
{
    public Guid Id { get; private set; }
    public string Title { get; private set; } = default!;
    public string? Description { get; private set; }
    public int Severity { get; private set; }
    public string Status { get; private set; } = IncidentStatus.Open;
    public Guid? AssignedTo { get; private set; }
    public Guid[] AlertIds { get; private set; } = Array.Empty<Guid>();
    public string[] MitreTechniques { get; private set; } = Array.Empty<string>();
    public string? RootCause { get; private set; }
    public string? ResolutionNotes { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }

    private Incident() { }

    public static Incident Create(
        string title,
        string? description,
        int severity,
        IEnumerable<Guid>? alertIds = null,
        IEnumerable<string>? mitreTechniques = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        var now = DateTimeOffset.UtcNow;
        return new Incident
        {
            Id              = Guid.NewGuid(),
            Title           = title.Trim(),
            Description     = description,
            Severity        = Math.Clamp(severity, 0, 100),
            Status          = IncidentStatus.Open,
            AlertIds        = (alertIds ?? Array.Empty<Guid>()).Distinct().ToArray(),
            MitreTechniques = (mitreTechniques ?? Array.Empty<string>()).Distinct().ToArray(),
            CreatedAt       = now,
            UpdatedAt       = now,
        };
    }

    public void ChangeStatus(string status)
    {
        if (!IncidentStatus.IsValid(status))
            throw new ArgumentException($"Invalid incident status '{status}'.", nameof(status));

        Status = status;
        ResolvedAt = status == IncidentStatus.Resolved ? DateTimeOffset.UtcNow : null;
        Touch();
    }

    public void Assign(Guid? userId)
    {
        AssignedTo = userId;
        Touch();
    }

    public void LinkAlerts(IEnumerable<Guid> alertIds)
    {
        AlertIds = AlertIds.Concat(alertIds).Distinct().ToArray();
        Touch();
    }

    public void UnlinkAlert(Guid alertId)
    {
        AlertIds = AlertIds.Where(id => id != alertId).ToArray();
        Touch();
    }

    /// <summary>
    /// Recomputes severity (from the strongest linked alert) and aggregated MITRE techniques.
    /// The caller supplies the values derived from the currently linked alerts.
    /// </summary>
    public void SyncFromAlerts(int maxSeverity, string[] mitreTechniques)
    {
        Severity = Math.Clamp(maxSeverity, 0, 100);
        MitreTechniques = mitreTechniques.Distinct().ToArray();
        Touch();
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
