using Ingestion.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ingestion.Infrastructure.Persistence;

public sealed class IngestionDbContext(DbContextOptions<IngestionDbContext> options) : DbContext(options)
{
    public DbSet<NormalizedEvent> Events => Set<NormalizedEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<NormalizedEvent>(b =>
        {
            b.ToTable("security_events");
            b.HasKey(e => new { e.Id, e.OccurredAt });
            b.Property(e => e.Id).HasColumnName("id");
            b.Property(e => e.AgentId).HasColumnName("agent_id");
            b.Property(e => e.EventType).HasColumnName("event_type").HasMaxLength(100).IsRequired();
            b.Property(e => e.OccurredAt).HasColumnName("occurred_at").IsRequired();
            b.Property(e => e.IngestedAt).HasColumnName("ingested_at").IsRequired();
            b.Property(e => e.Severity).HasColumnName("severity");
            b.Property(e => e.RawData).HasColumnName("raw_data").HasColumnType("jsonb").IsRequired();
            b.Property(e => e.Normalized).HasColumnName("normalized").HasColumnType("jsonb");
            b.Property(e => e.Fingerprint).HasColumnName("fingerprint").IsRequired();
            b.Property(e => e.SourceIp).HasColumnName("source_ip").HasColumnType("inet");
            b.Property(e => e.DestIp).HasColumnName("dest_ip").HasColumnType("inet");
            b.Property(e => e.SourceUser).HasColumnName("source_user");
            b.Property(e => e.SourceHost).HasColumnName("source_host");
            b.Property(e => e.ProcessName).HasColumnName("process_name");
        });
    }
}
