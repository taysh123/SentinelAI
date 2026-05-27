using Ingestion.Application;
using Ingestion.Application.Publishers;
using Ingestion.Application.Repositories;
using Ingestion.Infrastructure.Consumers;
using Ingestion.Infrastructure.Messaging;
using Ingestion.Infrastructure.Persistence;
using Ingestion.Infrastructure.Repositories;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ingestion.Infrastructure;

public static class ServiceExtensions
{
    public static IServiceCollection AddIngestionModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<IngestionDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("Postgres")));

        services.AddScoped<IEventRepository, EventRepository>();
        services.AddScoped<IEventPublisher, RabbitMqEventPublisher>();

        services.AddIngestionApplicationServices();

        return services;
    }

    /// <summary>Registers Ingestion consumers into an existing MassTransit configurator.</summary>
    public static void AddIngestionConsumers(this IBusRegistrationConfigurator cfg)
    {
        cfg.AddConsumer<NormalizationConsumer>();
    }
}
