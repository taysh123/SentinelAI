namespace Alerts.Application.Queries;

public sealed record AlertQuery(
    int Page = 1,
    int PageSize = 50,
    string? Status = null,
    int? MinSeverity = null,
    Guid? AgentId = null);

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public sealed record AlertStatusCounts(
    int New,
    int Acknowledged,
    int Investigating,
    int Closed,
    int Total);
