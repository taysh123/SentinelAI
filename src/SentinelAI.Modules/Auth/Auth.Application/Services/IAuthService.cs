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

    Task LogoutAsync(
        Guid userId,
        string refreshToken,
        CancellationToken ct = default);

    Task<UserDto?> GetCurrentUserAsync(Guid userId, CancellationToken ct = default);
}
