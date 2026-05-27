using Microsoft.Extensions.DependencyInjection;
using ThreatScoring.Application.Services;

namespace ThreatScoring.Application;

public static class ServiceExtensions
{
    public static IServiceCollection AddThreatScoringApplicationServices(
        this IServiceCollection services)
    {
        services.AddSingleton<ThreatScoreCalculator>();
        return services;
    }
}
