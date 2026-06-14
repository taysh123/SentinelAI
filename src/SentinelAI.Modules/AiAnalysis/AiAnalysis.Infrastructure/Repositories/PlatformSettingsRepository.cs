using AiAnalysis.Application.Repositories;
using AiAnalysis.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AiAnalysis.Infrastructure.Repositories;

internal sealed class PlatformSettingsRepository(AiAnalysisDbContext db)
    : IPlatformSettingsRepository
{
    public async Task<bool> GetAiModeEnabledAsync(CancellationToken ct = default)
    {
        var record = await db.PlatformSettings.AsNoTracking().FirstOrDefaultAsync(ct);
        return record?.AiModeEnabled ?? false;
    }

    public async Task SetAiModeEnabledAsync(
        bool enabled, string? updatedBy, CancellationToken ct = default)
    {
        var record = await db.PlatformSettings
            .FirstOrDefaultAsync(p => p.Id == PlatformSettingRecord.SingletonId, ct);

        if (record is null)
        {
            record = new PlatformSettingRecord { Id = PlatformSettingRecord.SingletonId };
            db.PlatformSettings.Add(record);
        }

        record.AiModeEnabled = enabled;
        record.UpdatedAt     = DateTime.UtcNow;
        record.UpdatedBy     = updatedBy;

        await db.SaveChangesAsync(ct);
    }
}
