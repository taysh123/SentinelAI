using Incidents.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Incidents.Infrastructure.Persistence;

public sealed class IncidentsDbContext(DbContextOptions<IncidentsDbContext> options) : DbContext(options)
{
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<IncidentTimelineEntry> Timeline => Set<IncidentTimelineEntry>();

    // Read-model projections of tables owned by other contexts.
    public DbSet<AlertLookupRecord> AlertLookups => Set<AlertLookupRecord>();
    public DbSet<UserLookupRecord> UserLookups => Set<UserLookupRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Incident>(e =>
        {
            e.ToTable("incidents");
            e.HasKey(i => i.Id);
            e.Property(i => i.Id).HasColumnName("id");
            e.Property(i => i.Title).HasColumnName("title").HasMaxLength(500);
            e.Property(i => i.Description).HasColumnName("description");
            e.Property(i => i.Severity).HasColumnName("severity");
            e.Property(i => i.Status).HasColumnName("status").HasMaxLength(30);
            e.Property(i => i.AssignedTo).HasColumnName("assigned_to");
            e.Property(i => i.AlertIds).HasColumnName("alert_ids").HasColumnType("uuid[]");
            e.Property(i => i.MitreTechniques).HasColumnName("mitre_techniques").HasColumnType("text[]");
            e.Property(i => i.RootCause).HasColumnName("root_cause");
            e.Property(i => i.ResolutionNotes).HasColumnName("resolution_notes");
            e.Property(i => i.CreatedAt).HasColumnName("created_at");
            e.Property(i => i.UpdatedAt).HasColumnName("updated_at");
            e.Property(i => i.ResolvedAt).HasColumnName("resolved_at");
        });

        modelBuilder.Entity<IncidentTimelineEntry>(e =>
        {
            e.ToTable("incident_timeline");
            e.HasKey(t => t.Id);
            e.Property(t => t.Id).HasColumnName("id");
            e.Property(t => t.IncidentId).HasColumnName("incident_id");
            e.Property(t => t.ActorId).HasColumnName("actor_id");
            e.Property(t => t.ActorType).HasColumnName("actor_type").HasMaxLength(20);
            e.Property(t => t.Action).HasColumnName("action").HasMaxLength(255);
            e.Property(t => t.Detail).HasColumnName("detail").HasColumnType("jsonb");
            e.Property(t => t.OccurredAt).HasColumnName("occurred_at");
            // Declare the FK so EF inserts the parent incident before its timeline entries.
            e.HasOne<Incident>()
                .WithMany()
                .HasForeignKey(t => t.IncidentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AlertLookupRecord>(e =>
        {
            e.ToTable("alerts");
            e.HasKey(a => a.Id);
            e.Property(a => a.Id).HasColumnName("id");
            e.Property(a => a.Title).HasColumnName("title");
            e.Property(a => a.Severity).HasColumnName("severity");
            e.Property(a => a.Status).HasColumnName("status");
            e.Property(a => a.SourceIp).HasColumnName("source_ip").HasColumnType("inet");
            e.Property(a => a.MitreTechniques).HasColumnName("mitre_techniques").HasColumnType("text[]");
            e.Property(a => a.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<UserLookupRecord>(e =>
        {
            e.ToTable("users");
            e.HasKey(u => u.Id);
            e.Property(u => u.Id).HasColumnName("id");
            e.Property(u => u.Email).HasColumnName("email");
        });
    }
}
