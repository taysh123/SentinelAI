using System.Security.Cryptography;
using System.Text;
using Auth.Application.DTOs;
using Auth.Domain.Entities;
using Microsoft.Extensions.Options;
using SentinelAI.SharedKernel.Audit;

namespace Auth.Application.Services;

public sealed class AuthService(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    ITokenService tokenService,
    IPasswordHasher passwordHasher,
    IGoogleTokenValidator googleValidator,
    IAuditLog auditLog,
    IOptions<JwtRefreshOptions> refreshOptions,
    IOptions<GoogleAuthOptions> googleOptions) : IAuthService
{
    private readonly JwtRefreshOptions _refreshOptions = refreshOptions.Value;
    private readonly GoogleAuthOptions _googleOptions = googleOptions.Value;

    public async Task<LoginResponse> LoginAsync(
        LoginRequest request,
        string? userAgent,
        string? ipAddress,
        CancellationToken ct = default)
    {
        var user = await users.GetByEmailAsync(request.Email, ct);

        // PasswordHash is null for Google-only accounts — they must use "Continue with Google".
        if (user is null || !user.IsActive || user.PasswordHash is null ||
            !passwordHasher.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid credentials.");

        user.RecordLogin();
        await users.SaveChangesAsync(ct);

        var response = await IssueTokensAsync(user, userAgent, ipAddress, Guid.NewGuid(), ct);

        await auditLog.WriteAsync(new AuditEntry(
            user.Id, "user", "login", "user", user.Id.ToString(),
            new { ipAddress }, ipAddress), ct);

        return response;
    }

    public async Task<LoginResponse> GoogleSignInAsync(
        string credential,
        string? userAgent,
        string? ipAddress,
        CancellationToken ct = default)
    {
        if (!googleValidator.IsConfigured)
            throw new InvalidOperationException("Google sign-in is not configured.");

        var info = await googleValidator.ValidateAsync(credential, ct);
        if (info is null || !info.EmailVerified)
            throw new UnauthorizedAccessException("Invalid or unverified Google credential.");

        // Match by stable Google subject first, then by email (links a pre-existing local account).
        var user = await users.GetByGoogleSubAsync(info.Subject, ct)
                   ?? await users.GetByEmailAsync(info.Email, ct);

        var isNew = user is null;
        if (user is null)
        {
            // First Google sign-in = signup: auto-create a local user with the default role.
            user = User.CreateExternal(info.Email, info.Name, _googleOptions.DefaultRole, info.Subject);
            await users.AddAsync(user, ct);
            await users.SaveChangesAsync(ct);
        }
        else if (user.GoogleSub is null)
        {
            user.LinkGoogle(info.Subject);
            await users.SaveChangesAsync(ct);
        }

        if (!user.IsActive)
            throw new UnauthorizedAccessException("User account is inactive.");

        user.RecordLogin();
        await users.SaveChangesAsync(ct);

        var response = await IssueTokensAsync(user, userAgent, ipAddress, Guid.NewGuid(), ct);

        await auditLog.WriteAsync(new AuditEntry(
            user.Id, "user", isNew ? "signup_google" : "login_google", "user", user.Id.ToString(),
            new { info.Email, ipAddress }, ipAddress), ct);

        return response;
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

        // Rotate within the same token family.
        return await IssueTokensAsync(user, userAgent, ipAddress, stored.FamilyId, ct);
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

    // Shared by login, Google sign-in, and refresh: mint a rotated refresh token + access token.
    private async Task<LoginResponse> IssueTokensAsync(
        User user, string? userAgent, string? ipAddress, Guid familyId, CancellationToken ct)
    {
        System.Net.IPAddress.TryParse(ipAddress, out var clientIp);

        var (rawRefresh, refreshHash) = tokenService.GenerateRefreshToken();
        var refreshToken = RefreshToken.Create(
            user.Id,
            refreshHash,
            familyId,
            DateTime.UtcNow.AddDays(_refreshOptions.RefreshTokenExpiryDays),
            userAgent,
            clientIp);

        await refreshTokens.AddAsync(refreshToken, ct);
        await refreshTokens.SaveChangesAsync(ct);

        var accessToken = tokenService.GenerateAccessToken(user);
        var expiry = tokenService.GetExpiry(accessToken) ?? DateTime.UtcNow.AddMinutes(15);

        return new LoginResponse(accessToken, rawRefresh, expiry, ToDto(user));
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
