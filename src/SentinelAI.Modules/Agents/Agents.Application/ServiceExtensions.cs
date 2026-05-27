using Microsoft.Extensions.DependencyInjection;

namespace Agents.Application;

public static class ServiceExtensions
{
    public static IServiceCollection AddAgentsApplicationServices(this IServiceCollection services)
    {
        return services;
    }
}
