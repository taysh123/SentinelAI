using Incidents.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Incidents.Application;

public static class ServiceExtensions
{
    public static IServiceCollection AddIncidentsApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IIncidentService, IncidentService>();
        return services;
    }
}
