namespace Detection.Domain.Entities;

public sealed class DetectionRule
{
    public Guid     Id                { get; private set; }
    public string   Name              { get; private set; } = string.Empty;
    public int      Tier              { get; private set; }
    public int      Severity          { get; private set; }
    public string[] MitreTechniques   { get; private set; } = [];
    public float    FalsePositiveRate { get; private set; }
    public string   Status            { get; private set; } = "active";

    private DetectionRule() { }
}
