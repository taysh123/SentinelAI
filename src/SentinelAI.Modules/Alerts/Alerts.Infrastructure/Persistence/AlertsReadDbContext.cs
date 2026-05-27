using Microsoft.EntityFrameworkCore;

namespace Alerts.Infrastructure.Persistence;

public sealed class AlertsReadDbContext(DbContextOptions<AlertsReadDbContext> options) : DbContext(options)
{
    public DbSet<AlertReadRecord> Alerts => Set<AlertReadRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AlertReadRecord>(e =>
        {
            e.ToTable("alerts");
            e.HasKey(a => a.Id);
            e.Property(a => a.MitreTechniques).HasColumnType("text[]");
            e.Property(a => a.ThreatScore).HasColumnName("threat_score");
            e.Property(a => a.AlertType).HasColumnName("alert_type");
            e.Property(a => a.DeduplicatedCount).HasColumnName("deduplicated_count");
            e.Property(a => a.SourceIp).HasColumnName("source_ip");
            e.Property(a => a.SourceUser).HasColumnName("source_user");
            e.Property(a => a.MitreTechniques).HasColumnName("mitre_techniques");
            e.Property(a => a.CreatedAt).HasColumnName("created_at");
            e.Property(a => a.UpdatedAt).HasColumnName("updated_at");
            e.Property(a => a.RuleId).HasColumnName("rule_id");
            e.Property(a => a.AgentId).HasColumnName("agent_id");
        });
    }
}
