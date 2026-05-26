using Microsoft.Extensions.DependencyInjection;

namespace Auth.Application;

public static class ServiceExtensions
{
    public static IServiceCollection AddAuthModule(this IServiceCollection services)
    {
        return services;
    }
}
