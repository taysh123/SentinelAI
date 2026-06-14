using Auth.Application.Services;
using Google.Apis.Auth;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Auth.Infrastructure.Services;

/// <summary>
/// Verifies Google ID tokens using the official Google.Apis.Auth library. The token signature is
/// checked against Google's published keys, and the audience is constrained to the configured
/// Client ID. No client secret and no platform-owned keys are involved.
/// </summary>
internal sealed class GoogleTokenValidator(
    IOptions<GoogleAuthOptions> options,
    ILogger<GoogleTokenValidator> logger) : IGoogleTokenValidator
{
    private readonly GoogleAuthOptions _options = options.Value;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.ClientId);

    public async Task<GoogleUserInfo?> ValidateAsync(string credential, CancellationToken ct = default)
    {
        if (!IsConfigured || string.IsNullOrWhiteSpace(credential))
            return null;

        try
        {
            var settings = new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = new[] { _options.ClientId! },
            };

            // Validates signature, issuer (accounts.google.com), audience, and expiry.
            var payload = await GoogleJsonWebSignature.ValidateAsync(credential, settings);

            return new GoogleUserInfo(
                Subject:       payload.Subject,
                Email:         payload.Email,
                EmailVerified: payload.EmailVerified,
                Name:          payload.Name);
        }
        catch (InvalidJwtException ex)
        {
            logger.LogWarning(ex, "Rejected invalid Google ID token");
            return null;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Google ID token validation failed");
            return null;
        }
    }
}
