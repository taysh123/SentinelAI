using System.Security.Claims;

namespace SentinelAI.SharedKernel.Security;

public static class ClaimsExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? throw new InvalidOperationException("User ID claim not present.");
        return Guid.Parse(value);
    }

    public static string GetRole(this ClaimsPrincipal principal)
        => principal.FindFirst(ClaimTypes.Role)?.Value
            ?? throw new InvalidOperationException("Role claim not present.");

    public static string GetJti(this ClaimsPrincipal principal)
        => principal.FindFirst(JwtClaimNames.Jti)?.Value
            ?? throw new InvalidOperationException("JTI claim not present.");
}

public static class JwtClaimNames
{
    public const string Jti  = "jti";
    public const string Role = "role";
}
