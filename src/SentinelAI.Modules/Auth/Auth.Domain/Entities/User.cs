namespace Auth.Domain.Entities;

public sealed class User
{
    public Guid Id { get; private set; }
    public string Email { get; private set; } = default!;
    // Null for external (Google) accounts — they have no local password.
    public string? PasswordHash { get; private set; }
    public string? FullName { get; private set; }
    public string Role { get; private set; } = default!;
    // 'local' for password accounts, 'google' for Google sign-in.
    public string AuthProvider { get; private set; } = "local";
    public string? GoogleSub { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime? LastLogin { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private User() { }

    /// <summary>Creates a local (email + password) account.</summary>
    public static User Create(string email, string passwordHash, string? fullName, string role)
    {
        ArgumentException.ThrowIfNullOrEmpty(email);
        ArgumentException.ThrowIfNullOrEmpty(passwordHash);
        ArgumentException.ThrowIfNullOrEmpty(role);

        return new User
        {
            Id = Guid.NewGuid(),
            Email = email.ToLowerInvariant(),
            PasswordHash = passwordHash,
            FullName = fullName,
            Role = role,
            AuthProvider = "local",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        };
    }

    /// <summary>
    /// Creates an external (Google) account on first sign-in. No local password — the identity
    /// provider authenticates the user; SentinelAI issues its own tokens afterwards.
    /// </summary>
    public static User CreateExternal(string email, string? fullName, string role, string googleSub)
    {
        ArgumentException.ThrowIfNullOrEmpty(email);
        ArgumentException.ThrowIfNullOrEmpty(role);
        ArgumentException.ThrowIfNullOrEmpty(googleSub);

        return new User
        {
            Id = Guid.NewGuid(),
            Email = email.ToLowerInvariant(),
            PasswordHash = null,
            FullName = fullName,
            Role = role,
            AuthProvider = "google",
            GoogleSub = googleSub,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        };
    }

    public void RecordLogin() => LastLogin = DateTime.UtcNow;
    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
    public void UpdatePassword(string newHash) => PasswordHash = newHash;

    /// <summary>Links a pre-existing local account to a Google identity (first Google sign-in).</summary>
    public void LinkGoogle(string googleSub)
    {
        ArgumentException.ThrowIfNullOrEmpty(googleSub);
        GoogleSub = googleSub;
        if (AuthProvider == "local") AuthProvider = "google";
    }
}
