using Incidents.Application.DTOs;
using Incidents.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SentinelAI.SharedKernel.Security;

namespace SentinelAI.Api.Controllers.Incidents;

[ApiController]
[Route("api/v1/incidents")]
[Authorize(Policy = PolicyNames.RequireViewer)]
public sealed class IncidentsController(IIncidentService incidents) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] string? status = null,
        CancellationToken ct = default)
        => Ok(await incidents.ListAsync(page, pageSize, status, ct));

    [HttpGet("summary")]
    public async Task<IActionResult> Summary(CancellationToken ct)
        => Ok(await incidents.SummaryAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var detail = await incidents.GetAsync(id, ct);
        return detail is null ? NotFound() : Ok(detail);
    }

    [HttpPost]
    [Authorize(Policy = PolicyNames.RequireAnalyst)]
    public async Task<IActionResult> Create([FromBody] CreateIncidentRequest request, CancellationToken ct)
    {
        var dto = await incidents.CreateAsync(request, User.GetUserId(), ct);
        return CreatedAtAction(nameof(Get), new { id = dto.Id }, dto);
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = PolicyNames.RequireAnalyst)]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateIncidentStatusRequest request, CancellationToken ct)
    {
        try
        {
            var dto = await incidents.ChangeStatusAsync(id, request.Status, User.GetUserId(), ct);
            return dto is null ? NotFound() : Ok(dto);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPatch("{id:guid}/assign")]
    [Authorize(Policy = PolicyNames.RequireAnalyst)]
    public async Task<IActionResult> Assign(Guid id, [FromBody] AssignIncidentRequest request, CancellationToken ct)
    {
        var dto = await incidents.AssignAsync(id, request.UserId, User.GetUserId(), ct);
        return dto is null ? NotFound() : Ok(dto);
    }

    [HttpPost("{id:guid}/notes")]
    [Authorize(Policy = PolicyNames.RequireAnalyst)]
    public async Task<IActionResult> AddNote(Guid id, [FromBody] AddIncidentNoteRequest request, CancellationToken ct)
    {
        try
        {
            var entry = await incidents.AddNoteAsync(id, request.Text, User.GetUserId(), ct);
            return entry is null ? NotFound() : Ok(entry);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id:guid}/alerts")]
    [Authorize(Policy = PolicyNames.RequireAnalyst)]
    public async Task<IActionResult> LinkAlerts(Guid id, [FromBody] LinkAlertsRequest request, CancellationToken ct)
    {
        var dto = await incidents.LinkAlertsAsync(id, request.AlertIds, User.GetUserId(), ct);
        return dto is null ? NotFound() : Ok(dto);
    }

    [HttpDelete("{id:guid}/alerts/{alertId:guid}")]
    [Authorize(Policy = PolicyNames.RequireAnalyst)]
    public async Task<IActionResult> UnlinkAlert(Guid id, Guid alertId, CancellationToken ct)
    {
        var dto = await incidents.UnlinkAlertAsync(id, alertId, User.GetUserId(), ct);
        return dto is null ? NotFound() : Ok(dto);
    }
}
