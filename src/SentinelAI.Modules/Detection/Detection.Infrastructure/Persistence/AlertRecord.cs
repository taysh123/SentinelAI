namespace Detection.Infrastructure.Persistence;

public sealed class AlertRecord
{
    public Guid        Id               { get; set; }
    public Guid?       RuleId           { get; set; }
    public Guid        AgentId          { get; set; }
    public string      AlertType        { get; set; } = string.Empty;
    public string      Title            { get; set; } = string.Empty;
    public string      Description      { get; set; } = string.Empty;
    public int         Severity         { get; set; }
    public string[]    MitreTechniques  { get; set; } = [];
    public string      Status           { get; set; } = "new";
    public string      Fingerprint      { get; set; } = string.Empty;
    public System.Net.IPAddress? SourceIp { get; set; }
    public string?     SourceUser       { get; set; }
    public int         DeduplicatedCount { get; set; } = 1;
    public DateTimeOffset CreatedAt     { get; set; }
    public DateTimeOffset UpdatedAt     { get; set; }
}
