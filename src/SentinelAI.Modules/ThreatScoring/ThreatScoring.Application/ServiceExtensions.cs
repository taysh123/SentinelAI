using Microsoft.Extensions.DependencyInjection;

namespace ThreatScoring.Application;

public static class ServiceExtensions
{
    public static IServiceCollection AddThreatScoringModule(this IServiceCollection services)
    {
        return services;
    }
}
