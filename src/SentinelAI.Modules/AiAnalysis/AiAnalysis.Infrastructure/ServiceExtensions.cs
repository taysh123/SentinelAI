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
        services.AddScoped<IAiAnalysisService,          MockAiAnalysisService>();

        return services;
    }
}
