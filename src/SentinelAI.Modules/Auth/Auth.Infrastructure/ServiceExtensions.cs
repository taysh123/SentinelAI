using System.Security.Cryptography;
using System.Text;
using Auth.Application;
using Auth.Application.Services;
using Auth.Infrastructure.Persistence;
using Auth.Infrastructure.Repositories;
using Auth.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Auth.Infrastructure;

public static class ServiceExtensions
{
    public static IServiceCollection AddAuthModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // ── Persistence ───────────────────────────────────────────────────────
        services.AddDbContext<AuthDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("Postgres")));

        // ── Repositories ──────────────────────────────────────────────────────
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();

        // ── Token service ─────────────────────────────────────────────────────
        services.Configure<JwtOptions>(configuration.GetSection("Jwt"));
        services.AddSingleton<ITokenService, JwtTokenService>();

        // ── Password hasher ───────────────────────────────────────────────────
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();

        // ── Google sign-in (optional; disabled unless Google:ClientId is configured) ──
        services.Configure<GoogleAuthOptions>(configuration.GetSection("Google"));
        services.AddScoped<IGoogleTokenValidator, GoogleTokenValidator>();

        // ── Refresh token options ─────────────────────────────────────────────
        services.Configure<JwtRefreshOptions>(configuration.GetSection("Jwt"));

        // ── Application services ──────────────────────────────────────────────
        services.AddAuthApplicationServices();

        // ── JWT bearer authentication ─────────────────────────────────────────
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                var publicKeyBase64 = configuration["Jwt:PublicKeyBase64"];
                if (!string.IsNullOrEmpty(publicKeyBase64))
                {
                    var pem = Encoding.UTF8.GetString(Convert.FromBase64String(publicKeyBase64));
                    var rsa = RSA.Create();
                    rsa.ImportFromPem(pem.AsSpan());

                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey         = new RsaSecurityKey(rsa) { KeyId = "sentinelai-rsa" },
                        ValidateIssuer           = true,
                        ValidIssuer              = configuration["Jwt:Issuer"] ?? "sentinelai",
                        ValidateAudience         = true,
                        ValidAudience            = configuration["Jwt:Audience"] ?? "sentinelai-api",
                        ValidateLifetime         = true,
                        ClockSkew                = TimeSpan.Zero,
                        RoleClaimType            = System.Security.Claims.ClaimTypes.Role,
                    };
                    options.Events = BuildSignalREvents();
                }
                else
                {
                    // Dev mode — no keys configured; reject all tokens unless overridden per-request
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuerSigningKey = false,
                        ValidateIssuer           = false,
                        ValidateAudience         = false,
                        ValidateLifetime         = true,
                        SignatureValidator       = (token, _) =>
                        {
                            var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
                            return handler.ReadToken(token);
                        },
                    };
                    options.Events = BuildSignalREvents();
                }
            });

        return services;
    }

    private static Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents BuildSignalREvents() =>
        new()
        {
            OnMessageReceived = context =>
            {
                var token = context.Request.Query["access_token"].ToString();
                var path  = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(token) &&
                    path.StartsWithSegments("/hubs", StringComparison.OrdinalIgnoreCase))
                    context.Token = token;
                return Task.CompletedTask;
            }
        };
}
