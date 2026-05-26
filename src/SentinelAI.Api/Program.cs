using Serilog;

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

    // ── SignalR ───────────────────────────────────────────────────────────────
    var signalRBuilder = builder.Services.AddSignalR();
    // Phase 4: enable Redis backplane for horizontal scaling
    // var redisConn = builder.Configuration.GetConnectionString("Redis");
    // if (!string.IsNullOrEmpty(redisConn))
    //     signalRBuilder.AddStackExchangeRedis(redisConn);

    // ── Auth ──────────────────────────────────────────────────────────────────
    builder.Services
        .AddAuthentication()
        .AddJwtBearer();          // configured via appsettings JwtBearer section

    builder.Services.AddAuthorizationBuilder()
        .AddPolicy(SentinelAI.SharedKernel.Security.PolicyNames.RequireAdmin,
            p => p.RequireRole(SentinelAI.SharedKernel.Security.RoleNames.Admin))
        .AddPolicy(SentinelAI.SharedKernel.Security.PolicyNames.RequireAnalyst,
            p => p.RequireRole(
                SentinelAI.SharedKernel.Security.RoleNames.Admin,
                SentinelAI.SharedKernel.Security.RoleNames.Analyst))
        .AddPolicy(SentinelAI.SharedKernel.Security.PolicyNames.RequireViewer,
            p => p.RequireRole(
                SentinelAI.SharedKernel.Security.RoleNames.Admin,
                SentinelAI.SharedKernel.Security.RoleNames.Analyst,
                SentinelAI.SharedKernel.Security.RoleNames.Viewer))
        .AddPolicy(SentinelAI.SharedKernel.Security.PolicyNames.RequireAgent,
            p => p.RequireRole(SentinelAI.SharedKernel.Security.RoleNames.Agent));

    // ── Module registrations (uncomment per phase) ────────────────────────────
    // Phase 1B:  builder.Services.AddAuthModule();
    // Phase 2:   builder.Services.AddAgentsModule();
    //            builder.Services.AddIngestionModule();
    // Phase 3:   builder.Services.AddDetectionModule();
    //            builder.Services.AddThreatScoringModule();
    // Phase 4:   builder.Services.AddAlertsModule();
    // Phase 5:   builder.Services.AddIncidentsModule();
    //            builder.Services.AddAiAnalysisModule();

    // ── OpenAPI ───────────────────────────────────────────────────────────────
    builder.Services.AddOpenApi();
    builder.Services.AddControllers();

    // ── Health checks (expand per phase) ─────────────────────────────────────
    builder.Services.AddHealthChecks();
    // Phase 2+: .AddNpgSql(pgConn).AddRedis(redisConn).AddRabbitMQ(...)

    var app = builder.Build();

    app.UseSerilogRequestLogging();
    app.UseCors("Frontend");

    if (app.Environment.IsDevelopment())
        app.MapOpenApi();

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();
    app.MapHealthChecks("/health");

    // Phase 4: map SignalR hubs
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
