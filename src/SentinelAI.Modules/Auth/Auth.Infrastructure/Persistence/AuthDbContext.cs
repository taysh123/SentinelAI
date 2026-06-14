using Auth.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Auth.Infrastructure.Persistence;

public sealed class AuthDbContext(DbContextOptions<AuthDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(b =>
        {
            b.ToTable("users");
            b.HasKey(u => u.Id);
            b.Property(u => u.Id).HasColumnName("id");
            b.Property(u => u.Email).HasColumnName("email").HasMaxLength(255).IsRequired();
            b.Property(u => u.PasswordHash).HasColumnName("password_hash");
            b.Property(u => u.FullName).HasColumnName("full_name").HasMaxLength(255);
            b.Property(u => u.Role).HasColumnName("role").HasMaxLength(50).IsRequired();
            b.Property(u => u.AuthProvider).HasColumnName("auth_provider").HasMaxLength(20).IsRequired();
            b.Property(u => u.GoogleSub).HasColumnName("google_sub");
            b.Property(u => u.IsActive).HasColumnName("is_active");
            b.Property(u => u.LastLogin).HasColumnName("last_login");
            b.Property(u => u.CreatedAt).HasColumnName("created_at");
            b.HasIndex(u => u.Email).IsUnique();
            b.HasIndex(u => u.GoogleSub).IsUnique();
        });

        modelBuilder.Entity<RefreshToken>(b =>
        {
            b.ToTable("refresh_tokens");
            b.HasKey(rt => rt.Id);
            b.Property(rt => rt.Id).HasColumnName("id");
            b.Property(rt => rt.UserId).HasColumnName("user_id");
            b.Property(rt => rt.TokenHash).HasColumnName("token_hash").IsRequired();
            b.Property(rt => rt.FamilyId).HasColumnName("family_id");
            b.Property(rt => rt.ExpiresAt).HasColumnName("expires_at");
            b.Property(rt => rt.Revoked).HasColumnName("revoked");
            b.Property(rt => rt.RevokedAt).HasColumnName("revoked_at");
            b.Property(rt => rt.IssuedAt).HasColumnName("issued_at");
            b.Property(rt => rt.UserAgent).HasColumnName("user_agent");
            b.Property(rt => rt.IpAddress).HasColumnName("ip_address");
            b.HasIndex(rt => rt.TokenHash).IsUnique();
            b.HasOne<User>()
                .WithMany()
                .HasForeignKey(rt => rt.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
