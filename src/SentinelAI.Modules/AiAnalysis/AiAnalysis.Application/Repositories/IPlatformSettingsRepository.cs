namespace AiAnalysis.Application.Repositories;

public interface IPlatformSettingsRepository
{
    Task<bool> GetAiModeEnabledAsync(CancellationToken ct = default);
    Task SetAiModeEnabledAsync(bool enabled, string? updatedBy, CancellationToken ct = default);
}
