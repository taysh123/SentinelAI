using Microsoft.EntityFrameworkCore;

namespace AiAnalysis.Infrastructure.Persistence;

public sealed class AiAnalysisDbContext(DbContextOptions<AiAnalysisDbContext> options)
    : DbContext(options)
{
    public DbSet<PlatformSettingRecord> PlatformSettings => Set<PlatformSettingRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PlatformSettingRecord>(e =>
        {
            e.ToTable("platform_settings");
            e.HasKey(p => p.Id);
            e.Property(p => p.Id).HasColumnName("id");
            e.Property(p => p.AiModeEnabled).HasColumnName("ai_mode_enabled");
            e.Property(p => p.UpdatedAt).HasColumnName("updated_at");
            e.Property(p => p.UpdatedBy).HasColumnName("updated_by");
        });
    }
}
