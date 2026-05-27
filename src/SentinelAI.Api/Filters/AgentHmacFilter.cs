using System.Security.Cryptography;
using System.Text;
using Agents.Application.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace SentinelAI.Api.Filters;

public sealed class AgentHmacFilter(
    IAgentRepository agents,
    ILogger<AgentHmacFilter> logger) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var request = context.HttpContext.Request;
        request.EnableBuffering();

        // Read entire body before MVC consumes it
        using var ms = new MemoryStream();
        await request.Body.CopyToAsync(ms, context.HttpContext.RequestAborted);
        var bodyBytes = ms.ToArray();
        request.Body.Position = 0;

        // Extract agentId from route
        if (!context.RouteData.Values.TryGetValue("agentId", out var agentIdObj)
            || !Guid.TryParse(agentIdObj?.ToString(), out var agentId))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var agent = await agents.GetByIdAsync(agentId, context.HttpContext.RequestAborted);
        if (agent is null)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var headerValue = request.Headers["X-Agent-HMAC"].FirstOrDefault() ?? "";
        if (string.IsNullOrEmpty(headerValue))
        {
            logger.LogWarning("Missing X-Agent-HMAC header from agent {AgentId}", agentId);
            context.Result = new UnauthorizedResult();
            return;
        }

        var keyBytes     = Encoding.UTF8.GetBytes(agent.HmacSecret);
        var computedHash = HMACSHA256.HashData(keyBytes, bodyBytes);
        var computedHex  = Convert.ToHexString(computedHash).ToLowerInvariant();
        var headerHex    = headerValue.ToLowerInvariant();

        var computedBytes = Encoding.ASCII.GetBytes(computedHex);
        var headerBytes   = Encoding.ASCII.GetBytes(headerHex);

        if (computedBytes.Length != headerBytes.Length
            || !CryptographicOperations.FixedTimeEquals(computedBytes, headerBytes))
        {
            logger.LogWarning("HMAC mismatch for agent {AgentId}", agentId);
            context.Result = new UnauthorizedResult();
            return;
        }

        await next();
    }
}
