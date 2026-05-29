using Detection.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Detection.Infrastructure.Persistence;

public sealed class DetectionDbContext(DbContextOptions<DetectionDbContext> options)
    : DbContext(options)
{
    public DbSet<DetectionRule> DetectionRules { get; set; } = null!;
    public DbSet<AlertRecord>   Alerts          { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DetectionRule>(e =>
        {
            e.ToTable("detection_rules");
            e.HasKey(r => r.Id);
            e.Property(r => r.Id).HasColumnName("id");
            e.Property(r => r.Name).HasColumnName("name").HasMaxLength(255).IsRequired();
            e.Property(r => r.Tier).HasColumnName("tier");
            e.Property(r => r.Severity).HasColumnName("severity");
            e.Property(r => r.MitreTechniques).HasColumnName("mitre_techniques").HasColumnType("text[]");
            e.Property(r => r.FalsePositiveRate).HasColumnName("false_positive_rate");
            e.Property(r => r.Status).HasColumnName("status").HasMaxLength(20);
        });

        modelBuilder.Entity<AlertRecord>(e =>
        {
            e.ToTable("alerts");
            e.HasKey(a => a.Id);
            e.Property(a => a.Id).HasColumnName("id");
            e.Property(a => a.RuleId).HasColumnName("rule_id");
            e.Property(a => a.AgentId).HasColumnName("agent_id");
            e.Property(a => a.AlertType).HasColumnName("alert_type").HasMaxLength(50);
            e.Property(a => a.Title).HasColumnName("title").HasMaxLength(500);
            e.Property(a => a.Description).HasColumnName("description");
            e.Property(a => a.Severity).HasColumnName("severity");
            e.Property(a => a.MitreTechniques).HasColumnName("mitre_techniques").HasColumnType("text[]");
            e.Property(a => a.Status).HasColumnName("status").HasMaxLength(30);
            e.Property(a => a.Fingerprint).HasColumnName("fingerprint");
            e.Property(a => a.SourceIp).HasColumnName("source_ip").HasColumnType("inet");
            e.Property(a => a.SourceUser).HasColumnName("source_user");
            e.Property(a => a.DeduplicatedCount).HasColumnName("deduplicated_count");
            e.Property(a => a.CreatedAt).HasColumnName("created_at");
            e.Property(a => a.UpdatedAt).HasColumnName("updated_at");
        });
    }
}
