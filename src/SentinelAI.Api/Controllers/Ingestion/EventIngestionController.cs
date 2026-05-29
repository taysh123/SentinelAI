using System.Text.Json;
using Ingestion.Application.DTOs;
using Ingestion.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SentinelAI.Api.Authentication;
using SentinelAI.SharedKernel.Security;

namespace SentinelAI.Api.Controllers.Ingestion;

[ApiController]
[Route("api/v1/agents")]
[Authorize(AuthenticationSchemes = AgentHmacAuthenticationHandler.SchemeName,
           Policy = PolicyNames.RequireAgent)]
public sealed class EventIngestionController(IIngestionService ingestionService) : ControllerBase
{
    [HttpPost("{agentId:guid}/events")]
    public async Task<IActionResult> IngestEventsAsync(Guid agentId, CancellationToken ct)
    {
        Request.Body.Position = 0;

        using var reader = new StreamReader(Request.Body, leaveOpen: true);
        var lines  = new List<IngestEventsRequest>();
        var errors = new List<EventError>();

        var lineIndex = 0;
        while (!reader.EndOfStream)
        {
            var line = await reader.ReadLineAsync(ct);
            if (string.IsNullOrWhiteSpace(line)) continue;

            try
            {
                var req = JsonSerializer.Deserialize<IngestEventsRequest>(line);
                if (req is not null)
                    lines.Add(req);
            }
            catch (JsonException ex)
            {
                errors.Add(new EventError(lineIndex, $"Invalid JSON: {ex.Message}"));
            }

            lineIndex++;
        }

        var response = await ingestionService.IngestAsync(agentId, lines, ct);

        // Merge parse errors with validation errors
        var allErrors = errors.Concat(response.Errors).ToList();
        var finalResponse = response with
        {
            Rejected = response.Rejected + errors.Count,
            Errors   = allErrors,
        };

        return Accepted(finalResponse);
    }
}
