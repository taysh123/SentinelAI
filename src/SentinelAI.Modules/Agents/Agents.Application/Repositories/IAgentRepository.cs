using Agents.Domain.Entities;

namespace Agents.Application.Repositories;

public interface IAgentRepository
{
    Task<Agent?> GetByIdAsync(Guid id, CancellationToken ct = default);
}
