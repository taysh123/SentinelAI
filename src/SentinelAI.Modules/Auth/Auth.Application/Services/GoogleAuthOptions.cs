namespace Auth.Application.Services;

/// <summary>
/// Google sign-in configuration. Bound from the "Google" config section. The Client ID is
/// supplied by the deployer (env var GOOGLE_CLIENT_ID) — the platform ships no Google keys.
/// When ClientId is empty, Google sign-in is disabled and the endpoint reports it.
/// </summary>
public sealed class GoogleAuthOptions
{
    public string? ClientId { get; set; }

    /// <summary>Role assigned to a user auto-created on their first Google sign-in.</summary>
    public string DefaultRole { get; set; } = "analyst";
}
