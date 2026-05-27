namespace Detection.Domain.Interfaces;

public interface IWindowStateStore
{
    Task<long> IncrementAsync(string key, TimeSpan ttl, CancellationToken ct);
    Task<long> GetWindowCountAsync(string currentKey, string previousKey, CancellationToken ct);
    Task AddToHllAsync(string key, string value, TimeSpan ttl, CancellationToken ct);
    Task<long> GetHllCountAsync(string key, CancellationToken ct);
}
