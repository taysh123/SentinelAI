using AiAnalysis.Application.Repositories;
using AiAnalysis.Application.Services;
using AiAnalysis.Infrastructure.Persistence;
using AiAnalysis.Infrastructure.Repositories;
using AiAnalysis.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AiAnalysis.Infrastructure;

public static class ServiceExtensions
{
    public static IServiceCollection AddAiAnalysisInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<AiAnalysisDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("Postgres")));

        services.AddScoped<IPlatformSettingsRepository, PlatformSettingsRepository>();
        services.AddScoped<IAiModeService,              AiModeService>();

        // Provider seam: the analysis provider is chosen by configuration so a future
        // user-key-gated Claude/OpenAI provider can be slotted in without touching callers or
        // the frontend. Today only "mock" ships — it is deterministic, makes no external calls,
        // requires no API key, and is the safe default for the free path.
        //
        // To add a real provider later:
        //   1. Implement IAiAnalysisService (read the user-supplied key from configuration).
        //   2. Add a case below keyed on AiAnalysis:Provider (e.g. "claude").
        //   3. Optionally wrap it in a caching decorator keyed `alert:ai:{alertId}` (Redis) —
        //      deferred for the mock since it is CPU-cheap and deterministic.
        var provider = configuration["AiAnalysis:Provider"] ?? "mock";
        switch (provider.ToLowerInvariant())
        {
            case "mock":
            default:
                services.AddScoped<IAiAnalysisService, MockAiAnalysisService>();
                break;
        }

        return services;
    }
}
