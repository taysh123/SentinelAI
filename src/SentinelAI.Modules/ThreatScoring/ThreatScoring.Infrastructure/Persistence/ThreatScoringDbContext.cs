using Microsoft.EntityFrameworkCore;

namespace ThreatScoring.Infrastructure.Persistence;

public sealed class ThreatScoringDbContext(DbContextOptions<ThreatScoringDbContext> options)
    : DbContext(options)
{
    public DbSet<AlertScoreRecord> Alerts { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AlertScoreRecord>(e =>
        {
            e.ToTable("alerts");
            e.HasKey(a => a.Id);
            e.Property(a => a.Id).HasColumnName("id");
            e.Property(a => a.ThreatScore).HasColumnName("threat_score");
            e.Property(a => a.UpdatedAt).HasColumnName("updated_at");
        });
    }
}

public sealed class AlertScoreRecord
{
    public Guid   Id          { get; set; }
    public float? ThreatScore { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
