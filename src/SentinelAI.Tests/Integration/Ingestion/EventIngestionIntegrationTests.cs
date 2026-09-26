using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Agents.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

namespace SentinelAI.Tests.Integration.Ingestion;

public sealed class EventIngestionIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("sentinelai_test")
        .WithUsername("test_user")
        .WithPassword("test_pass")
        .Build();

    private readonly RabbitMqContainer _rabbit = new RabbitMqBuilder()
        .WithImage("rabbitmq:3.13-management-alpine")
        .Build();

    private WebApplicationFactory<Program> _factory = null!;

    private static readonly Guid   TestAgentId     = Guid.Parse("deadbeef-dead-beef-dead-beefdeadbeef");
    private static readonly string TestHmacSecret  = "test-hmac-secret-for-integration-tests";

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _rabbit.StartAsync());
        await SeedTestDatabaseAsync();

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting(
                    "ConnectionStrings:Postgres",
                    _postgres.GetConnectionString());
                builder.UseSetting(
                    "ConnectionStrings:RabbitMq",
                    $"amqp://guest:guest@{_rabbit.Hostname}:{_rabbit.GetMappedPublicPort(5672)}");
                // Skip JWT validation in tests
                builder.UseSetting("Jwt:PublicKeyBase64", "");
            });
    }

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
        await _rabbit.DisposeAsync();
    }

    [Fact]
    public async Task PostEvents_WithValidPayloadAndHmac_Returns202()
    {
        var client = _factory.CreateClient();

        var ndjson = BuildNdjson([
            new { event_type = "auth_failure", occurred_at = DateTimeOffset.UtcNow.AddSeconds(-5),
                  severity = 60, raw_data = new { host = "server1" }, source_ip = "10.0.0.1" }
        ]);

        var content = new StringContent(ndjson, Encoding.UTF8, "application/x-ndjson");
        var hmac    = ComputeHmac(ndjson, TestHmacSecret);
        content.Headers.Add("X-Agent-HMAC", hmac);

        // Use a pre-generated agent JWT for the test agent
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", GenerateAgentJwt());

        var response = await client.PostAsync(
            $"/api/v1/agents/{TestAgentId}/events", content);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);

        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("batchId");
        body.Should().Contain("\"accepted\":1");
    }

    [Fact]
    public async Task PostEvents_WithInvalidHmac_Returns401()
    {
        var client = _factory.CreateClient();

        var ndjson = BuildNdjson([
            new { event_type = "auth_failure", occurred_at = DateTimeOffset.UtcNow,
                  severity = 50, raw_data = new { } }
        ]);

        var content = new StringContent(ndjson, Encoding.UTF8, "application/x-ndjson");
        content.Headers.Add("X-Agent-HMAC", "bad0000000000000000000000000000000000000000000000000000000000000");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", GenerateAgentJwt());

        var response = await client.PostAsync(
            $"/api/v1/agents/{TestAgentId}/events", content);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string BuildNdjson(IEnumerable<object> events) =>
        string.Join('\n', events.Select(e => JsonSerializer.Serialize(e))) + '\n';

    private static string ComputeHmac(string body, string secret)
    {
        var key   = Encoding.UTF8.GetBytes(secret);
        var data  = Encoding.UTF8.GetBytes(body);
        var hash  = HMACSHA256.HashData(key, data);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private async Task SeedTestDatabaseAsync()
    {
        var connStr = _postgres.GetConnectionString();

        // Apply init.sql
        var initSqlPath = Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "infra", "postgres", "init.sql");

        if (File.Exists(initSqlPath))
        {
            var initSql = await File.ReadAllTextAsync(initSqlPath);
            var optBuilder = new DbContextOptionsBuilder<AgentsDbContext>()
                .UseNpgsql(connStr);

            using var db = new AgentsDbContext(optBuilder.Options);

            // Run the whole script via a raw command, not EF's ExecuteSqlRaw: init.sql contains
            // literal '{' / '}' (e.g. JSONB defaults like '{}') that ExecuteSqlRaw's composite
            // format-string parser chokes on even with zero interpolation args.
            var connection = db.Database.GetDbConnection();
            await connection.OpenAsync();
            await using (var command = connection.CreateCommand())
            {
                command.CommandText = initSql;
                await command.ExecuteNonQueryAsync();
            }

            // init.sql seeds this same agent id with its own dev secret — upsert so the test's
            // known secret always wins (needed for the HMAC signature below to validate).
            await db.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO agents (id, host_id, secret_hash, status)
                VALUES ({0}, {1}, {2}, 'healthy')
                ON CONFLICT (id) DO UPDATE SET secret_hash = EXCLUDED.secret_hash, status = EXCLUDED.status
                """,
                TestAgentId, "test-host-01", TestHmacSecret);
        }
    }

    // Returns an unsigned JWT token for the test agent (sig validation is disabled in test)
    private static string GenerateAgentJwt()
    {
        var header  = Base64UrlEncode("""{"alg":"none","typ":"JWT"}""");
        var payload = Base64UrlEncode($$"""
            {"sub":"{{TestAgentId}}","role":"agent","iss":"sentinelai",
             "aud":"sentinelai-api","exp":{{DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds()}}}
            """);
        return $"{header}.{payload}.";
    }

    private static string Base64UrlEncode(string value) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(value))
               .TrimEnd('=')
               .Replace('+', '-')
               .Replace('/', '_');
}
