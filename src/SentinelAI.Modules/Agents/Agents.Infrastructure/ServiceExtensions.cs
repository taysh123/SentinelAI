using Agents.Application;
using Agents.Application.Repositories;
using Agents.Infrastructure.Persistence;
using Agents.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Agents.Infrastructure;

public static class ServiceExtensions
{
    public static IServiceCollection AddAgentsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<AgentsDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("Postgres")));

        services.AddScoped<IAgentRepository, AgentRepository>();

        services.AddAgentsApplicationServices();

        return services;
    }
}
