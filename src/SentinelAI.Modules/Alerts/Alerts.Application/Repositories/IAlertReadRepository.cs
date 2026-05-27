using Alerts.Application.DTOs;
using Alerts.Application.Queries;

namespace Alerts.Application.Repositories;

public interface IAlertReadRepository
{
    Task<PagedResult<AlertDto>> GetPagedAsync(AlertQuery query, CancellationToken ct);
    Task<AlertStatusCounts> GetSummaryAsync(CancellationToken ct);
    Task UpdateStatusAsync(Guid id, string status, CancellationToken ct);
    Task<AlertDto?> GetByIdAsync(Guid id, CancellationToken ct);
}
