using Microsoft.Extensions.DependencyInjection;

namespace Ingestion.Application;

public static class ServiceExtensions
{
    public static IServiceCollection AddIngestionModule(this IServiceCollection services)
    {
        return services;
    }
}
