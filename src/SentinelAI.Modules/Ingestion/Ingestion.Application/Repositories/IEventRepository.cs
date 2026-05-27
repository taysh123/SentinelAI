using Ingestion.Domain.Entities;

namespace Ingestion.Application.Repositories;

public interface IEventRepository
{
    Task SaveAsync(NormalizedEvent @event, CancellationToken ct = default);
}
