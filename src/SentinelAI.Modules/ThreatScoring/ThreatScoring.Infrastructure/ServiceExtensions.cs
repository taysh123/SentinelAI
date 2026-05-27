using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ThreatScoring.Application;
using ThreatScoring.Application.Repositories;
using ThreatScoring.Infrastructure.Consumers;
using ThreatScoring.Infrastructure.Persistence;
using ThreatScoring.Infrastructure.Repositories;

namespace ThreatScoring.Infrastructure;

public static class ServiceExtensions
{
    public static IServiceCollection AddThreatScoringModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<ThreatScoringDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("Postgres")));

        services.AddScoped<IThreatScoreRepository, ThreatScoreRepository>();

        services.AddThreatScoringApplicationServices();

        return services;
    }

    public static void AddThreatScoringConsumers(this IBusRegistrationConfigurator cfg)
    {
        cfg.AddConsumer<ThreatScoringConsumer>();
    }
}
