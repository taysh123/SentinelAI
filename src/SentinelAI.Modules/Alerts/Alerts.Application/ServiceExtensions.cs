using Microsoft.Extensions.DependencyInjection;

namespace Alerts.Application;

public static class ServiceExtensions
{
    public static IServiceCollection AddAlertsApplicationServices(this IServiceCollection services)
    {
        return services;
    }
}
