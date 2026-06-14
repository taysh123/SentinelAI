using AiAnalysis.Application.Repositories;
using AiAnalysis.Application.Services;

namespace AiAnalysis.Infrastructure.Services;

internal sealed class AiModeService(IPlatformSettingsRepository repository) : IAiModeService
{
    public Task<bool> IsEnabledAsync(CancellationToken ct = default) =>
        repository.GetAiModeEnabledAsync(ct);

    public Task SetEnabledAsync(bool enabled, string? updatedBy, CancellationToken ct = default) =>
        repository.SetAiModeEnabledAsync(enabled, updatedBy, ct);
}
