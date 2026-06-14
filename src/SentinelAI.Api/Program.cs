using AiAnalysis.Application;
using AiAnalysis.Infrastructure;
using Agents.Infrastructure;
using Alerts.Infrastructure;
using Alerts.Infrastructure.Hubs;
using Incidents.Infrastructure;
using Incidents.Infrastructure.Hubs;
using Auth.Infrastructure;
using Detection.Infrastructure;
using Ingestion.Infrastructure;
using MassTransit;
using StackExchange.Redis;
using ThreatScoring.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.RateLimiting;
using Serilog;
using SentinelAI.Api.Authentication;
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

    // ── Agent HMAC authentication scheme ─────────────────────────────────────
    // Runs at UseAuthentication() phase — before UseAuthorization().
    // In Development: accepts the plain-text secret seeded in init.sql.
    builder.Services.AddAuthentication()
        .AddScheme<AuthenticationSchemeOptions, AgentHmacAuthenticationHandler>(
            AgentHmacAuthenticationHandler.SchemeName, _ => { });

    // ── Agents module (Phase 2) ───────────────────────────────────────────────
    builder.Services.AddAgentsModule(builder.Configuration);

    // ── Ingestion module (Phase 2) ────────────────────────────────────────────
    builder.Services.AddIngestionModule(builder.Configuration);

    // ── Detection module (Phase 3) ────────────────────────────────────────────
    builder.Services.AddDetectionModule(builder.Configuration);

    // ── ThreatScoring module (Phase 3) ────────────────────────────────────────
    builder.Services.AddThreatScoringModule(builder.Configuration);

    // ── Alerts module (Phase 4) ───────────────────────────────────────────────
    builder.Services.AddAlertsModule(builder.Configuration);

    // ── Incidents module (Phase 5C) ───────────────────────────────────────────
    builder.Services.AddIncidentsModule(builder.Configuration);

    // ── AiAnalysis module (Phase 5) ───────────────────────────────────────────
    builder.Services.AddAiAnalysisModule();
    builder.Services.AddAiAnalysisInfrastructure(builder.Configuration);

    // ── MassTransit / RabbitMQ ────────────────────────────────────────────────
    builder.Services.AddMassTransit(x =>
    {
        x.AddIngestionConsumers();
        x.AddDetectionConsumers();
        x.AddThreatScoringConsumers();
        x.AddAlertsConsumers();

        x.UsingRabbitMq((ctx, cfg) =>
        {
            var rawUri = builder.Configuration.GetConnectionString("RabbitMq")
                         ?? "amqp://sentinel:dev_only_password@localhost:5672";
            var uri    = new Uri(rawUri);
            var parts  = uri.UserInfo.Split(':', 2);
            var user   = parts.Length > 0 ? Uri.UnescapeDataString(parts[0]) : "guest";
            var pass   = parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : "guest";

            cfg.Host(uri.Host, (ushort)(uri.Port > 0 ? uri.Port : 5672), "/", h =>
            {
                h.Username(user);
                h.Password(pass);
            });

            cfg.ReceiveEndpoint("events.normalize", ep =>
            {
                ep.ConfigureConsumer<Ingestion.Infrastructure.Consumers.NormalizationConsumer>(ctx);
                ep.UseMessageRetry(r => r.Intervals(
                    TimeSpan.FromMilliseconds(500),
                    TimeSpan.FromSeconds(1),
                    TimeSpan.FromSeconds(2)));
            });

            cfg.ReceiveEndpoint("events.detect", ep =>
            {
                ep.ConfigureConsumer<Detection.Infrastructure.Consumers.DetectionConsumer>(ctx);
                ep.UseMessageRetry(r => r.Intervals(
                    TimeSpan.FromMilliseconds(500),
                    TimeSpan.FromSeconds(1),
                    TimeSpan.FromSeconds(2)));
            });

            cfg.ReceiveEndpoint("alerts.score", ep =>
            {
                ep.ConfigureConsumer<ThreatScoring.Infrastructure.Consumers.ThreatScoringConsumer>(ctx);
                ep.UseMessageRetry(r => r.Intervals(
                    TimeSpan.FromMilliseconds(500),
                    TimeSpan.FromSeconds(1),
                    TimeSpan.FromSeconds(2)));
            });

            cfg.ReceiveEndpoint("alerts.stream", ep =>
            {
                ep.ConfigureConsumer<Alerts.Infrastructure.Consumers.AlertStreamConsumer>(ctx);
                ep.UseMessageRetry(r => r.Intervals(
                    TimeSpan.FromMilliseconds(500),
                    TimeSpan.FromSeconds(1),
                    TimeSpan.FromSeconds(2)));
            });
        });
    });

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
    var redisConn = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
    builder.Services.AddSignalR()
        .AddStackExchangeRedis(redisConn, opts =>
            opts.Configuration.ChannelPrefix = RedisChannel.Literal("sentinelai"));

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

    app.UseRouting();
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();
    app.MapHealthChecks("/health");

    app.MapHub<AlertHub>("/hubs/alerts");
    app.MapHub<IncidentHub>("/hubs/incidents");
    // Phase 5+: app.MapHub<AgentCommandHub>("/hubs/agents");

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
