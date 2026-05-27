using Ingestion.Application.Repositories;
using Ingestion.Domain.Entities;
using Ingestion.Infrastructure.Persistence;

namespace Ingestion.Infrastructure.Repositories;

internal sealed class EventRepository(IngestionDbContext db) : IEventRepository
{
    public async Task SaveAsync(NormalizedEvent @event, CancellationToken ct = default)
    {
        await db.Events.AddAsync(@event, ct);
        await db.SaveChangesAsync(ct);
    }
}
