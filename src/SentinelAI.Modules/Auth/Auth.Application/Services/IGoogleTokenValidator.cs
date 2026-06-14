namespace Auth.Application.Services;

/// <summary>Verified identity extracted from a Google ID token.</summary>
public sealed record GoogleUserInfo(
    string  Subject,        // Google 'sub' — stable unique user id
    string  Email,
    bool    EmailVerified,
    string? Name);

/// <summary>
/// Validates a Google ID token (signature, issuer, audience, expiry). The concrete
/// implementation lives in Infrastructure so the Application layer stays free of the Google SDK.
/// </summary>
public interface IGoogleTokenValidator
{
    /// <summary>True only when a Google Client ID has been configured by the deployer.</summary>
    bool IsConfigured { get; }

    /// <summary>Returns the verified user info, or null if the token is missing/invalid.</summary>
    Task<GoogleUserInfo?> ValidateAsync(string credential, CancellationToken ct = default);
}
