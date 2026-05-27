using Agents.Application.Repositories;
using Agents.Domain.Entities;
using Agents.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Agents.Infrastructure.Repositories;

internal sealed class AgentRepository(AgentsDbContext db) : IAgentRepository
{
    public Task<Agent?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Agents.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id, ct);
}
