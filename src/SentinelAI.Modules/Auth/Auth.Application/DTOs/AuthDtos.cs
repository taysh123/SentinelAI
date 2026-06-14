namespace Auth.Application.DTOs;

public sealed record LoginRequest(string Email, string Password);

public sealed record GoogleSignInRequest(string Credential);

public sealed record TokenRefreshRequest(string RefreshToken);

public sealed record LogoutRequest(string RefreshToken);

public sealed record LoginResponse(
    string AccessToken,
    string RefreshToken,
    DateTime AccessTokenExpiry,
    UserDto User
);

public sealed record UserDto(
    Guid Id,
    string Email,
    string? FullName,
    string Role
);
