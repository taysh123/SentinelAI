namespace AiAnalysis.Infrastructure.Persistence;

public sealed class PlatformSettingRecord
{
    /// <summary>Well-known fixed UUID — enforces singleton at the application layer.</summary>
    public static readonly Guid SingletonId =
        Guid.Parse("00000000-0000-0000-0000-000000000001");

    public Guid    Id            { get; set; } = SingletonId;
    public bool    AiModeEnabled { get; set; } = false;
    public DateTime UpdatedAt    { get; set; } = DateTime.UtcNow;
    public string? UpdatedBy     { get; set; }
}
