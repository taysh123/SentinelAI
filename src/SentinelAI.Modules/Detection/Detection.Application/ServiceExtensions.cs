using Detection.Application.Detectors;
using Detection.Application.Orchestrator;
using Detection.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace Detection.Application;

public static class ServiceExtensions
{
    public static IServiceCollection AddDetectionApplicationServices(
        this IServiceCollection services)
    {
        services.AddScoped<IDetector, BruteForceDetector>();
        services.AddScoped<IDetector, SuspiciousPowerShellDetector>();
        services.AddScoped<IDetector, PortScanDetector>();
        services.AddScoped<IDetector, PrivilegeEscalationDetector>();

        services.AddScoped<IDetectorOrchestrator, DetectorOrchestrator>();

        return services;
    }
}
