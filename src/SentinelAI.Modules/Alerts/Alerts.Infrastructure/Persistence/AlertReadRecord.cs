namespace Alerts.Infrastructure.Persistence;

public sealed class AlertReadRecord
{
    public Guid Id              { get; set; }
    public Guid? RuleId         { get; set; }
    public Guid AgentId         { get; set; }
    public string AlertType     { get; set; } = "";
    public string Title         { get; set; } = "";
    public string Description   { get; set; } = "";
    public int Severity         { get; set; }
    public float? ThreatScore   { get; set; }
    public string[] MitreTechniques { get; set; } = [];
    public string Status        { get; set; } = "new";
    public string Fingerprint   { get; set; } = "";
    public int DeduplicatedCount { get; set; } = 1;
    public System.Net.IPAddress? SourceIp { get; set; }
    public string? SourceUser   { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
