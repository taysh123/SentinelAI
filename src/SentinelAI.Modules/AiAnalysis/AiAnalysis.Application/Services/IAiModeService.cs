namespace AiAnalysis.Application.Services;

public interface IAiModeService
{
    Task<bool> IsEnabledAsync(CancellationToken ct = default);
    Task SetEnabledAsync(bool enabled, string? updatedBy, CancellationToken ct = default);
}
