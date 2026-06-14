using Incidents.Application;
using Incidents.Application.Repositories;
using Incidents.Application.Services;
using Incidents.Infrastructure.Persistence;
using Incidents.Infrastructure.Repositories;
using Incidents.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Incidents.Infrastructure;

public static class ServiceExtensions
{
    public static IServiceCollection AddIncidentsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<IncidentsDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("Postgres")));

        services.AddScoped<IIncidentRepository, IncidentRepository>();
        services.AddScoped<IIncidentBroadcaster, IncidentBroadcaster>();

        services.AddIncidentsApplicationServices();

        return services;
    }
}
