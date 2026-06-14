using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AiAnalysis.Infrastructure.Persistence;

// Used by `dotnet ef migrations add` — not loaded at runtime.
public sealed class AiAnalysisDesignTimeDbContextFactory
    : IDesignTimeDbContextFactory<AiAnalysisDbContext>
{
    public AiAnalysisDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AiAnalysisDbContext>()
            .UseNpgsql(
                Environment.GetEnvironmentVariable("ConnectionStrings__Postgres")
                ?? "Host=localhost;Port=5433;Database=sentinelai;Username=sentinel;Password=changeme_dev")
            .Options;

        return new AiAnalysisDbContext(options);
    }
}
