using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Agents.Application.Repositories;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using SentinelAI.SharedKernel.Security;

namespace SentinelAI.Api.Authentication;

public sealed class AgentHmacAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IAgentRepository agents,
    IHostEnvironment environment)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "AgentHmac";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.ContainsKey("X-Agent-HMAC"))
            return AuthenticateResult.NoResult();

        if (!Context.GetRouteData().Values.TryGetValue("agentId", out var agentIdObj)
            || !Guid.TryParse(agentIdObj?.ToString(), out var agentId))
            return AuthenticateResult.Fail("Missing or invalid agentId in route");

        var agent = await agents.GetByIdAsync(agentId, Context.RequestAborted);
        if (agent is null)
        {
            Logger.LogWarning("Agent {AgentId} not found during HMAC authentication", agentId);
            return AuthenticateResult.Fail("Agent not found");
        }

        Request.EnableBuffering();
        using var ms = new MemoryStream();
        await Request.Body.CopyToAsync(ms, Context.RequestAborted);
        var bodyBytes = ms.ToArray();
        Request.Body.Position = 0;

        var headerValue = Request.Headers["X-Agent-HMAC"].FirstOrDefault() ?? "";
        var keyBytes     = Encoding.UTF8.GetBytes(agent.HmacSecret);
        var computedHash = HMACSHA256.HashData(keyBytes, bodyBytes);
        var computedHex  = Convert.ToHexString(computedHash).ToLowerInvariant();

        var computedBytes = Encoding.ASCII.GetBytes(computedHex);
        var headerBytes   = Encoding.ASCII.GetBytes(headerValue.ToLowerInvariant());

        if (computedBytes.Length != headerBytes.Length
            || !CryptographicOperations.FixedTimeEquals(computedBytes, headerBytes))
        {
            Logger.LogWarning("HMAC mismatch for agent {AgentId}", agentId);
            return AuthenticateResult.Fail("HMAC validation failed");
        }

        Logger.LogInformation("HMAC authenticated agent {AgentId}", agentId);

        if (environment.IsDevelopment())
            Logger.LogWarning(
                "[DEV] Agent {AgentId} authenticated via plain-text secret. Rotate secret before deploying to production.",
                agentId);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, agentId.ToString()),
            new Claim(ClaimTypes.Role, RoleNames.Agent),
        };
        var identity  = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket    = new AuthenticationTicket(principal, SchemeName);

        return AuthenticateResult.Success(ticket);
    }
}
