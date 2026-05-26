using Microsoft.Extensions.DependencyInjection;

namespace AiAnalysis.Application;

public static class ServiceExtensions
{
    public static IServiceCollection AddAiAnalysisModule(this IServiceCollection services)
    {
        return services;
    }
}
