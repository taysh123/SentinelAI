using AiAnalysis.Application.DTOs;
using AiAnalysis.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SentinelAI.SharedKernel.Audit;
using SentinelAI.SharedKernel.Security;

namespace SentinelAI.Api.Controllers.Settings;

[ApiController]
[Route("api/v1/settings")]
[Authorize]
public sealed class SettingsController(
    IAiModeService aiMode,
    IAuditLog      auditLog) : ControllerBase
{
    [HttpGet("platform")]
    public async Task<IActionResult> GetPlatformSettings(CancellationToken ct)
    {
        var enabled = await aiMode.IsEnabledAsync(ct);
        return Ok(new PlatformSettingsDto(enabled));
    }

    [HttpPatch("platform")]
    [Authorize(Policy = PolicyNames.RequireAdmin)]
    public async Task<IActionResult> UpdatePlatformSettings(
        [FromBody] UpdatePlatformSettingsRequest request,
        CancellationToken ct)
    {
        var actorId = User.GetUserId();
        await aiMode.SetEnabledAsync(request.AiModeEnabled, actorId.ToString(), ct);

        await auditLog.WriteAsync(new AuditEntry(
            actorId,
            "user",
            request.AiModeEnabled ? "ai_mode.enabled" : "ai_mode.disabled",
            "platform_settings",
            "singleton",
            new { request.AiModeEnabled },
            HttpContext.Connection.RemoteIpAddress?.ToString()), ct);

        var enabled = await aiMode.IsEnabledAsync(ct);
        return Ok(new PlatformSettingsDto(enabled));
    }
}

public sealed record UpdatePlatformSettingsRequest(bool AiModeEnabled);
