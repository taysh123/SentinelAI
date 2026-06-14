using Auth.Application.DTOs;
using Auth.Application.Services;
using Auth.Domain.Entities;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using SentinelAI.SharedKernel.Audit;

namespace SentinelAI.Tests.Unit.Auth;

public sealed class AuthServiceTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IRefreshTokenRepository _refreshTokens = Substitute.For<IRefreshTokenRepository>();
    private readonly ITokenService _tokenService = Substitute.For<ITokenService>();
    private readonly IPasswordHasher _passwordHasher = Substitute.For<IPasswordHasher>();
    private readonly IGoogleTokenValidator _googleValidator = Substitute.For<IGoogleTokenValidator>();
    private readonly IAuditLog _auditLog = Substitute.For<IAuditLog>();
    private readonly AuthService _sut;

    private static readonly IOptions<JwtRefreshOptions> DefaultRefreshOptions =
        Options.Create(new JwtRefreshOptions { RefreshTokenExpiryDays = 7 });

    private static readonly IOptions<GoogleAuthOptions> DefaultGoogleOptions =
        Options.Create(new GoogleAuthOptions { ClientId = "test-client-id", DefaultRole = "analyst" });

    public AuthServiceTests()
    {
        _sut = new AuthService(
            _users, _refreshTokens, _tokenService, _passwordHasher, _googleValidator, _auditLog,
            DefaultRefreshOptions, DefaultGoogleOptions);
    }

    // ── Login ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsTokens()
    {
        var user = User.Create("analyst@test.com", "hash", "Test Analyst", "analyst");
        _users.GetByEmailAsync("analyst@test.com").Returns(user);
        _passwordHasher.Verify("secret", "hash").Returns(true);
        _tokenService.GenerateAccessToken(user).Returns("access-token");
        _tokenService.GenerateRefreshToken().Returns(("raw-refresh", "hashed-refresh"));
        _tokenService.GetExpiry("access-token").Returns(DateTime.UtcNow.AddMinutes(15));

        var result = await _sut.LoginAsync(
            new LoginRequest("analyst@test.com", "secret"), null, null);

        result.AccessToken.Should().Be("access-token");
        result.RefreshToken.Should().Be("raw-refresh");
        result.User.Email.Should().Be("analyst@test.com");
        await _refreshTokens.Received(1).AddAsync(Arg.Any<RefreshToken>());
    }

    [Fact]
    public async Task LoginAsync_WithUnknownEmail_ThrowsUnauthorized()
    {
        _users.GetByEmailAsync(Arg.Any<string>()).Returns((User?)null);

        var act = () => _sut.LoginAsync(new LoginRequest("nobody@x.com", "pw"), null, null);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task LoginAsync_WithWrongPassword_ThrowsUnauthorized()
    {
        var user = User.Create("a@b.com", "hash", null, "analyst");
        _users.GetByEmailAsync("a@b.com").Returns(user);
        _passwordHasher.Verify("wrong", "hash").Returns(false);

        var act = () => _sut.LoginAsync(new LoginRequest("a@b.com", "wrong"), null, null);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task LoginAsync_WithInactiveUser_ThrowsUnauthorized()
    {
        var user = User.Create("a@b.com", "hash", null, "analyst");
        user.Deactivate();
        _users.GetByEmailAsync("a@b.com").Returns(user);

        var act = () => _sut.LoginAsync(new LoginRequest("a@b.com", "pw"), null, null);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    // ── Refresh ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task RefreshAsync_WithValidToken_RotatesAndReturnsNewTokens()
    {
        var user = User.Create("u@x.com", "hash", null, "analyst");
        var storedToken = RefreshToken.Create(
            user.Id, "stored-hash", Guid.NewGuid(), DateTime.UtcNow.AddDays(7));

        _refreshTokens.GetByHashAsync(Arg.Any<string>()).Returns(storedToken);
        _users.GetByIdAsync(user.Id).Returns(user);
        _tokenService.GenerateAccessToken(user).Returns("new-access");
        _tokenService.GenerateRefreshToken().Returns(("new-raw", "new-hash"));
        _tokenService.GetExpiry("new-access").Returns(DateTime.UtcNow.AddMinutes(15));

        // Use a fixed raw token whose SHA256 matches "stored-hash" — service hashes the input
        // We just need the stored token to return from the mock
        var result = await _sut.RefreshAsync("any-raw-token", null, null);

        storedToken.Revoked.Should().BeTrue();
        result.AccessToken.Should().Be("new-access");
        result.RefreshToken.Should().Be("new-raw");
        await _refreshTokens.Received(1).AddAsync(Arg.Any<RefreshToken>());
    }

    [Fact]
    public async Task RefreshAsync_WithRevokedToken_ThrowsUnauthorized()
    {
        var token = RefreshToken.Create(Guid.NewGuid(), "hash", Guid.NewGuid(), DateTime.UtcNow.AddDays(1));
        token.Revoke();
        _refreshTokens.GetByHashAsync(Arg.Any<string>()).Returns(token);

        var act = () => _sut.RefreshAsync("raw", null, null);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task RefreshAsync_WithExpiredToken_ThrowsUnauthorized()
    {
        var token = RefreshToken.Create(Guid.NewGuid(), "hash", Guid.NewGuid(), DateTime.UtcNow.AddDays(-1));
        _refreshTokens.GetByHashAsync(Arg.Any<string>()).Returns(token);

        var act = () => _sut.RefreshAsync("raw", null, null);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task RefreshAsync_WithNonExistentToken_ThrowsUnauthorized()
    {
        _refreshTokens.GetByHashAsync(Arg.Any<string>()).Returns((RefreshToken?)null);

        var act = () => _sut.RefreshAsync("raw", null, null);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    // ── Logout ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task LogoutAsync_WithValidToken_RevokesIt()
    {
        var userId = Guid.NewGuid();
        var token = RefreshToken.Create(userId, "hash", Guid.NewGuid(), DateTime.UtcNow.AddDays(1));
        _refreshTokens.GetByHashAsync(Arg.Any<string>()).Returns(token);

        await _sut.LogoutAsync(userId, "any-raw");

        token.Revoked.Should().BeTrue();
        await _refreshTokens.Received(1).SaveChangesAsync();
    }

    // ── GetCurrentUser ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetCurrentUserAsync_WithExistingUser_ReturnsDto()
    {
        var user = User.Create("me@x.com", "hash", "Me", "analyst");
        _users.GetByIdAsync(user.Id).Returns(user);

        var dto = await _sut.GetCurrentUserAsync(user.Id);

        dto.Should().NotBeNull();
        dto!.Email.Should().Be("me@x.com");
        dto.Role.Should().Be("analyst");
    }

    [Fact]
    public async Task GetCurrentUserAsync_WithUnknownId_ReturnsNull()
    {
        _users.GetByIdAsync(Arg.Any<Guid>()).Returns((User?)null);

        var dto = await _sut.GetCurrentUserAsync(Guid.NewGuid());

        dto.Should().BeNull();
    }

    // ── Google sign-in (signup + login) ────────────────────────────────────────

    private void StubTokenIssuance()
    {
        _tokenService.GenerateAccessToken(Arg.Any<User>()).Returns("access-token");
        _tokenService.GenerateRefreshToken().Returns(("raw-refresh", "hashed-refresh"));
        _tokenService.GetExpiry("access-token").Returns(DateTime.UtcNow.AddMinutes(15));
    }

    [Fact]
    public async Task GoogleSignInAsync_FirstTime_CreatesUserWithDefaultRole()
    {
        _googleValidator.IsConfigured.Returns(true);
        _googleValidator.ValidateAsync("id-token", Arg.Any<CancellationToken>())
            .Returns(new GoogleUserInfo("google-sub-1", "new@gmail.com", true, "New User"));
        _users.GetByGoogleSubAsync("google-sub-1").Returns((User?)null);
        _users.GetByEmailAsync("new@gmail.com").Returns((User?)null);
        StubTokenIssuance();

        var result = await _sut.GoogleSignInAsync("id-token", null, null);

        result.AccessToken.Should().Be("access-token");
        result.User.Email.Should().Be("new@gmail.com");
        await _users.Received(1).AddAsync(Arg.Is<User>(u =>
            u.Email == "new@gmail.com" && u.Role == "analyst" &&
            u.AuthProvider == "google" && u.GoogleSub == "google-sub-1" &&
            u.PasswordHash == null));
    }

    [Fact]
    public async Task GoogleSignInAsync_ReturningUser_ReusesExistingAndDoesNotCreate()
    {
        var existing = User.CreateExternal("repeat@gmail.com", "Repeat", "analyst", "google-sub-2");
        _googleValidator.IsConfigured.Returns(true);
        _googleValidator.ValidateAsync("id-token", Arg.Any<CancellationToken>())
            .Returns(new GoogleUserInfo("google-sub-2", "repeat@gmail.com", true, "Repeat"));
        _users.GetByGoogleSubAsync("google-sub-2").Returns(existing);
        StubTokenIssuance();

        var result = await _sut.GoogleSignInAsync("id-token", null, null);

        result.User.Email.Should().Be("repeat@gmail.com");
        await _users.DidNotReceive().AddAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task GoogleSignInAsync_UnverifiedEmail_ThrowsUnauthorized()
    {
        _googleValidator.IsConfigured.Returns(true);
        _googleValidator.ValidateAsync("id-token", Arg.Any<CancellationToken>())
            .Returns(new GoogleUserInfo("sub", "unverified@gmail.com", false, "X"));

        var act = () => _sut.GoogleSignInAsync("id-token", null, null);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        await _users.DidNotReceive().AddAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task GoogleSignInAsync_NotConfigured_ThrowsInvalidOperation()
    {
        _googleValidator.IsConfigured.Returns(false);

        var act = () => _sut.GoogleSignInAsync("id-token", null, null);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task LoginAsync_GoogleOnlyAccount_CannotPasswordLogin()
    {
        // External account has a null password hash → password login must be rejected.
        var external = User.CreateExternal("google@gmail.com", "G", "analyst", "google-sub-3");
        _users.GetByEmailAsync("google@gmail.com").Returns(external);

        var act = () => _sut.LoginAsync(new LoginRequest("google@gmail.com", "anything"), null, null);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }
}
