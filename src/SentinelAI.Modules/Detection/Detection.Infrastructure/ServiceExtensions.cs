using Detection.Application;
using Detection.Application.Publishers;
using Detection.Application.Repositories;
using Detection.Domain.Interfaces;
using Detection.Infrastructure.Consumers;
using Detection.Infrastructure.Messaging;
using Detection.Infrastructure.Persistence;
using Detection.Infrastructure.Repositories;
using Detection.Infrastructure.State;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Detection.Infrastructure;

public static class ServiceExtensions
{
    public static IServiceCollection AddDetectionModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<DetectionDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("Postgres")));

        var redisConn = configuration.GetConnectionString("Redis")
                        ?? "localhost:6379";
        services.AddSingleton<IConnectionMultiplexer>(
            ConnectionMultiplexer.Connect(redisConn));

        services.AddScoped<IWindowStateStore, RedisWindowStateStore>();
        services.AddScoped<IDetectionRuleRepository, DetectionRuleRepository>();
        services.AddScoped<IAlertRepository, AlertRepository>();
        services.AddScoped<IAlertPublisher, RabbitMqAlertPublisher>();

        services.AddDetectionApplicationServices();

        return services;
    }

    public static void AddDetectionConsumers(this IBusRegistrationConfigurator cfg)
    {
        cfg.AddConsumer<DetectionConsumer>();
    }
}
