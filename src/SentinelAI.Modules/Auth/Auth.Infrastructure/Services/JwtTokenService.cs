using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Auth.Application.Services;
using Auth.Domain.Entities;
using Microsoft.IdentityModel.Tokens;

namespace Auth.Infrastructure.Services;

internal sealed class JwtTokenService : ITokenService
{
    private readonly RsaSecurityKey _signingKey;
    private readonly JwtOptions _options;
    private readonly JwtSecurityTokenHandler _handler = new();

    public JwtTokenService(Microsoft.Extensions.Options.IOptions<JwtOptions> options)
    {
        _options = options.Value;

        if (string.IsNullOrEmpty(_options.PrivateKeyBase64))
            throw new InvalidOperationException(
                "JWT private key not configured. Set Jwt:PrivateKeyBase64 (base64-encoded PEM).");

        _signingKey = LoadRsaKey(_options.PrivateKeyBase64, isPrivate: true);
    }

    public string GenerateAccessToken(User user)
    {
        var claims = new Claim[]
        {
            new(JwtRegisteredClaimNames.Sub,   user.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti,   Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.Role,               user.Role),
            new(JwtRegisteredClaimNames.Iat,
                DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(),
                ClaimValueTypes.Integer64),
        };

        var descriptor = new SecurityTokenDescriptor
        {
            Subject            = new ClaimsIdentity(claims),
            Expires            = DateTime.UtcNow.AddMinutes(_options.AccessTokenExpiryMinutes),
            Issuer             = _options.Issuer,
            Audience           = _options.Audience,
            SigningCredentials = new SigningCredentials(_signingKey, SecurityAlgorithms.RsaSha256),
        };

        return _handler.WriteToken(_handler.CreateToken(descriptor));
    }

    public (string rawToken, string tokenHash) GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        var raw = Base64UrlEncoder.Encode(bytes);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)))
                          .ToLowerInvariant();
        return (raw, hash);
    }

    public string? GetJti(string accessToken)
    {
        try
        {
            var token = _handler.ReadJwtToken(accessToken);
            return token.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Jti)?.Value;
        }
        catch { return null; }
    }

    public DateTime? GetExpiry(string accessToken)
    {
        try
        {
            var token = _handler.ReadJwtToken(accessToken);
            return token.ValidTo == DateTime.MinValue ? null : token.ValidTo;
        }
        catch { return null; }
    }

    private static RsaSecurityKey LoadRsaKey(string base64Pem, bool isPrivate)
    {
        var pem = Encoding.UTF8.GetString(Convert.FromBase64String(base64Pem));
        var rsa = RSA.Create();
        rsa.ImportFromPem(pem.AsSpan());
        return new RsaSecurityKey(rsa) { KeyId = "sentinelai-rsa" };
    }
}

public sealed class JwtOptions
{
    public string Issuer { get; set; } = "sentinelai";
    public string Audience { get; set; } = "sentinelai-api";
    public int AccessTokenExpiryMinutes { get; set; } = 15;
    public string? PrivateKeyBase64 { get; set; }
    public string? PublicKeyBase64 { get; set; }
}
