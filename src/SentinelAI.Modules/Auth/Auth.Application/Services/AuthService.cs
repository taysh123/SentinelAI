using System.Security.Cryptography;
using System.Text;
using Auth.Application.DTOs;
using Auth.Domain.Entities;
using SentinelAI.SharedKernel.Audit;

namespace Auth.Application.Services;

public sealed class AuthService(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    ITokenService tokenService,
    IPasswordHasher passwordHasher,
    IAuditLog auditLog,
    Microsoft.Extensions.Options.IOptions<JwtRefreshOptions> refreshOptions) : IAuthService
{
    private readonly JwtRefreshOptions _refreshOptions = refreshOptions.Value;

    public async Task<LoginResponse> LoginAsync(
        LoginRequest request,
        string? userAgent,
        string? ipAddress,
        CancellationToken ct = default)
    {
        var user = await users.GetByEmailAsync(request.Email, ct);

        if (user is null || !user.IsActive || !passwordHasher.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid credentials.");

        user.RecordLogin();
        await users.SaveChangesAsync(ct);

        System.Net.IPAddress.TryParse(ipAddress, out var clientIp);

        var (rawRefresh, refreshHash) = tokenService.GenerateRefreshToken();
        var refreshToken = RefreshToken.Create(
            user.Id,
            refreshHash,
            Guid.NewGuid(),
            DateTime.UtcNow.AddDays(_refreshOptions.RefreshTokenExpiryDays),
            userAgent,
            clientIp);

        await refreshTokens.AddAsync(refreshToken, ct);
        await refreshTokens.SaveChangesAsync(ct);

        var accessToken = tokenService.GenerateAccessToken(user);
        var expiry = tokenService.GetExpiry(accessToken) ?? DateTime.UtcNow.AddMinutes(15);

        await auditLog.WriteAsync(new AuditEntry(
            user.Id, "user", "login", "user", user.Id.ToString(),
            new { ipAddress }, ipAddress), ct);

        return new LoginResponse(accessToken, rawRefresh, expiry, ToDto(user));
    }

    public async Task<LoginResponse> RefreshAsync(
        string refreshToken,
        string? userAgent,
        string? ipAddress,
        CancellationToken ct = default)
    {
        var tokenHash = HashToken(refreshToken);
        var stored = await refreshTokens.GetByHashAsync(tokenHash, ct);

        if (stored is null || !stored.IsValid())
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        stored.Revoke();
        await refreshTokens.SaveChangesAsync(ct);

        var user = await users.GetByIdAsync(stored.UserId, ct);
        if (user is null || !user.IsActive)
            throw new UnauthorizedAccessException("User not found or inactive.");

        System.Net.IPAddress.TryParse(ipAddress, out var clientIp);

        var (newRawRefresh, newRefreshHash) = tokenService.GenerateRefreshToken();
        var newRefreshToken = RefreshToken.Create(
            user.Id,
            newRefreshHash,
            stored.FamilyId,
            DateTime.UtcNow.AddDays(_refreshOptions.RefreshTokenExpiryDays),
            userAgent,
            clientIp);

        await refreshTokens.AddAsync(newRefreshToken, ct);
        await refreshTokens.SaveChangesAsync(ct);

        var accessToken = tokenService.GenerateAccessToken(user);
        var expiry = tokenService.GetExpiry(accessToken) ?? DateTime.UtcNow.AddMinutes(15);

        return new LoginResponse(accessToken, newRawRefresh, expiry, ToDto(user));
    }

    public async Task LogoutAsync(
        Guid userId,
        string refreshToken,
        CancellationToken ct = default)
    {
        var tokenHash = HashToken(refreshToken);
        var stored = await refreshTokens.GetByHashAsync(tokenHash, ct);

        if (stored is not null && stored.UserId == userId)
        {
            stored.Revoke();
            await refreshTokens.SaveChangesAsync(ct);
        }

        // TODO Phase 4: add access token JTI to Redis blacklist for replay prevention

        await auditLog.WriteAsync(new AuditEntry(
            userId, "user", "logout", "user", userId.ToString(),
            null, null), ct);
    }

    public async Task<UserDto?> GetCurrentUserAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await users.GetByIdAsync(userId, ct);
        return user is null ? null : ToDto(user);
    }

    private static string HashToken(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static UserDto ToDto(User user) =>
        new(user.Id, user.Email, user.FullName, user.Role);
}

public sealed class JwtRefreshOptions
{
    public int RefreshTokenExpiryDays { get; set; } = 7;
}
