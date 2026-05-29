namespace Auth.Domain.Entities;

public sealed class RefreshToken
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = default!;
    public Guid FamilyId { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public bool Revoked { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public DateTime IssuedAt { get; private set; }
    public string? UserAgent { get; private set; }
    public System.Net.IPAddress? IpAddress { get; private set; }

    private RefreshToken() { }

    public static RefreshToken Create(
        Guid userId,
        string tokenHash,
        Guid familyId,
        DateTime expiresAt,
        string? userAgent = null,
        System.Net.IPAddress? ipAddress = null)
    {
        return new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = tokenHash,
            FamilyId = familyId,
            ExpiresAt = expiresAt,
            Revoked = false,
            IssuedAt = DateTime.UtcNow,
            UserAgent = userAgent,
            IpAddress = ipAddress,
        };
    }

    public void Revoke()
    {
        Revoked = true;
        RevokedAt = DateTime.UtcNow;
    }

    public bool IsValid() => !Revoked && ExpiresAt > DateTime.UtcNow;
}
