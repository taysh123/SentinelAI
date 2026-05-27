using Alerts.Application;
using Alerts.Application.Repositories;
using Alerts.Infrastructure.Consumers;
using Alerts.Infrastructure.Persistence;
using Alerts.Infrastructure.Repositories;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Alerts.Infrastructure;

public static class ServiceExtensions
{
    public static IServiceCollection AddAlertsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<AlertsReadDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("Postgres")));

        services.AddScoped<IAlertReadRepository, AlertReadRepository>();

        services.AddAlertsApplicationServices();

        return services;
    }

    public static IBusRegistrationConfigurator AddAlertsConsumers(
        this IBusRegistrationConfigurator configurator)
    {
        configurator.AddConsumer<AlertStreamConsumer>();
        return configurator;
    }
}
