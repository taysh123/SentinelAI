using Microsoft.Extensions.DependencyInjection;

namespace Detection.Application;

public static class ServiceExtensions
{
    public static IServiceCollection AddDetectionModule(this IServiceCollection services)
    {
        return services;
    }
}
