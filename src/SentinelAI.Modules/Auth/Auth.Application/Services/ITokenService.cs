using Auth.Domain.Entities;

namespace Auth.Application.Services;

public interface ITokenService
{
    string GenerateAccessToken(User user);

    /// <returns>rawToken (sent to client), tokenHash (stored in DB)</returns>
    (string rawToken, string tokenHash) GenerateRefreshToken();

    string? GetJti(string accessToken);
    DateTime? GetExpiry(string accessToken);
}
