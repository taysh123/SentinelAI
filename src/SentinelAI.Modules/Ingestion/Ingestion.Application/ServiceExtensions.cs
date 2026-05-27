using FluentValidation;
using Ingestion.Application.Services;
using Ingestion.Application.Validators;
using Microsoft.Extensions.DependencyInjection;

namespace Ingestion.Application;

public static class ServiceExtensions
{
    public static IServiceCollection AddIngestionApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IIngestionService, IngestionService>();
        services.AddScoped<IValidator<DTOs.IngestEventsRequest>, RawEventValidator>();
        return services;
    }
}
