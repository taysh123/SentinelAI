using Auth.Application.DTOs;

namespace Auth.Application.Services;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(
        LoginRequest request,
        string? userAgent,
        string? ipAddress,
        CancellationToken ct = default);

    Task<LoginResponse> RefreshAsync(
        string refreshToken,
        string? userAgent,
        string? ipAddress,
        CancellationToken ct = default);

    /// <summary>
    /// Signs in (or, on first use, signs up) a user with a Google ID token. Throws
    /// <see cref="InvalidOperationException"/> when Google sign-in is not configured and
    /// <see cref="UnauthorizedAccessException"/> when the token is invalid/unverified.
    /// </summary>
    Task<LoginResponse> GoogleSignInAsync(
        string credential,
        string? userAgent,
        string? ipAddress,
        CancellationToken ct = default);

    Task LogoutAsync(
        Guid userId,
        string refreshToken,
        CancellationToken ct = default);

    Task<UserDto?> GetCurrentUserAsync(Guid userId, CancellationToken ct = default);
}
