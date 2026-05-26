using Auth.Infrastructure;
using Microsoft.AspNetCore.RateLimiting;
using Serilog;
using SentinelAI.SharedKernel.Audit;
using SentinelAI.SharedKernel.Security;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting SentinelAI API");

    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((ctx, services, cfg) =>
        cfg.ReadFrom.Configuration(ctx.Configuration)
           .ReadFrom.Services(services)
           .Enrich.FromLogContext());

    // ── CORS ─────────────────────────────────────────────────────────────────
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("Frontend", policy =>
        {
            var origins = builder.Configuration
                .GetSection("Cors:AllowedOrigins")
                .Get<string[]>() ?? ["http://localhost:3000"];

            policy.WithOrigins(origins)
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials();
        });
    });

    // ── Rate limiting (must be registered before AddAuthModule) ──────────────
    builder.Services.AddRateLimiter(opt =>
        opt.AddSlidingWindowLimiter("auth", limiter =>
        {
            limiter.Window            = TimeSpan.FromMinutes(1);
            limiter.SegmentsPerWindow = 6;
            limiter.PermitLimit       = 10;
            limiter.QueueLimit        = 0;
        }));

    // ── Audit log (no-op until persistence module is ready) ──────────────────
    builder.Services.AddSingleton<IAuditLog, NoOpAuditLog>();

    // ── Auth module (Phase 1B) ────────────────────────────────────────────────
    builder.Services.AddAuthModule(builder.Configuration);

    // ── Authorization policies ────────────────────────────────────────────────
    builder.Services.AddAuthorizationBuilder()
        .AddPolicy(PolicyNames.RequireAdmin,
            p => p.RequireRole(RoleNames.Admin))
        .AddPolicy(PolicyNames.RequireAnalyst,
            p => p.RequireRole(RoleNames.Admin, RoleNames.Analyst))
        .AddPolicy(PolicyNames.RequireViewer,
            p => p.RequireRole(RoleNames.Admin, RoleNames.Analyst, RoleNames.Viewer))
        .AddPolicy(PolicyNames.RequireAgent,
            p => p.RequireRole(RoleNames.Agent));

    // ── SignalR ───────────────────────────────────────────────────────────────
    builder.Services.AddSignalR();
    // Phase 4: .AddStackExchangeRedis(redisConn)

    // ── Module registrations (uncomment per phase) ────────────────────────────
    // Phase 2:  builder.Services.AddAgentsModule(builder.Configuration);
    //           builder.Services.AddIngestionModule(builder.Configuration);
    // Phase 3:  builder.Services.AddDetectionModule(builder.Configuration);
    //           builder.Services.AddThreatScoringModule(builder.Configuration);
    // Phase 4:  builder.Services.AddAlertsModule(builder.Configuration);
    // Phase 5:  builder.Services.AddIncidentsModule(builder.Configuration);
    //           builder.Services.AddAiAnalysisModule(builder.Configuration);

    // ── OpenAPI ───────────────────────────────────────────────────────────────
    builder.Services.AddOpenApi();
    builder.Services.AddControllers();

    // ── Health checks ─────────────────────────────────────────────────────────
    builder.Services.AddHealthChecks();
    // Phase 2+: .AddNpgSql(...).AddRedis(...).AddRabbitMQ(...)

    var app = builder.Build();

    app.UseSerilogRequestLogging();
    app.UseCors("Frontend");

    // Rate limiting must run before auth (see security-architecture.md)
    app.UseRateLimiter();

    if (app.Environment.IsDevelopment())
        app.MapOpenApi();

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();
    app.MapHealthChecks("/health");

    // Phase 4: SignalR hubs
    // app.MapHub<AlertHub>("/hubs/alerts");
    // app.MapHub<AgentCommandHub>("/hubs/agents");

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "SentinelAI API terminated unexpectedly");
    return 1;
}
finally
{
    Log.CloseAndFlush();
}

return 0;

// ── Internal helpers ──────────────────────────────────────────────────────────

/// <summary>No-op audit log — replaced with real implementation when Postgres is configured.</summary>
file sealed class NoOpAuditLog : IAuditLog
{
    public Task WriteAsync(AuditEntry entry, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}
