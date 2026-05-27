using Agents.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Agents.Infrastructure.Persistence;

public sealed class AgentsDbContext(DbContextOptions<AgentsDbContext> options) : DbContext(options)
{
    public DbSet<Agent> Agents => Set<Agent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Agent>(b =>
        {
            b.ToTable("agents");
            b.HasKey(a => a.Id);
            b.Property(a => a.Id).HasColumnName("id");
            b.Property(a => a.HostId).HasColumnName("host_id").HasMaxLength(255).IsRequired();
            b.Property(a => a.HmacSecret).HasColumnName("secret_hash").IsRequired();
            b.Property(a => a.Status).HasColumnName("status").HasMaxLength(20).IsRequired();
            b.Property(a => a.LastHeartbeat).HasColumnName("last_heartbeat");
            b.Property(a => a.RegisteredAt).HasColumnName("registered_at");
        });
    }
}
