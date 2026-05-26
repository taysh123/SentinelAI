using Microsoft.Extensions.DependencyInjection;

namespace Incidents.Application;

public static class ServiceExtensions
{
    public static IServiceCollection AddIncidentsModule(this IServiceCollection services)
    {
        return services;
    }
}
