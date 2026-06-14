namespace Incidents.Infrastructure.Persistence;

/// <summary>
/// Read-only projection of the alerts table used to render an incident's linked alerts and to
/// derive incident severity/MITRE. This is a read-model only — it does not import the Alerts
/// bounded context's domain entity.
/// </summary>
public sealed class AlertLookupRecord
{
    public Guid Id { get; set; }
    public string Title { get; set; } = default!;
    public int Severity { get; set; }
    public string Status { get; set; } = default!;
    public System.Net.IPAddress? SourceIp { get; set; }
    public string[] MitreTechniques { get; set; } = Array.Empty<string>();
    public DateTimeOffset CreatedAt { get; set; }
}
