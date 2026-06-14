using Microsoft.Extensions.DependencyInjection;

namespace AiAnalysis.Application;

public static class ServiceExtensions
{
    /// <summary>
    /// Registers application-layer service contracts.
    /// Implementations are registered by AddAiAnalysisInfrastructure in the Infrastructure project.
    /// </summary>
    public static IServiceCollection AddAiAnalysisModule(this IServiceCollection services)
    {
        return services;
    }
}
