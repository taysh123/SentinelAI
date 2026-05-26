# SentinelAI — Testing Strategy

## Philosophy

SentinelAI is a security platform. Incorrect detection logic, auth bugs, or broken ingestion pipelines have real consequences. Testing is not optional.

**Priorities** (highest to lowest):
1. Detection engine logic (correctness of security decisions)
2. Auth flows (JWT lifecycle, RBAC enforcement)
3. Event ingestion pipeline (data integrity, HMAC validation)
4. Threat scoring (formula correctness, edge cases)
5. Alert streaming (deduplication, SignalR delivery)
6. API contracts (response shapes, error handling)

---

## Test Pyramid

```
         ╱‾‾‾‾‾‾╲
        ╱  E2E   ╲        (few, high value)
       ╱──────────╲
      ╱ Integration ╲      (moderate, per context boundary)
     ╱──────────────╲
    ╱   Unit Tests    ╲    (many, fast, isolated)
   ╱──────────────────╲
```

---

## 1. Unit Tests

**Location**: `src/SentinelAI.Tests/Unit/`

**What to unit test**:
- Every `IDetector` implementation — true positive and false negative scenarios
- `CompositeScorer` — all scoring factors individually and combined
- Domain entities with invariants — `Alert.Acknowledge()`, `Incident.Escalate()`
- JWT token generation and validation logic
- HMAC computation and verification
- Rule DSL condition evaluation

**What NOT to unit test**:
- Repositories (test against real DB in integration tests)
- SignalR hubs (test behavior via integration tests)
- Controllers (thin, tested by integration tests)

**Framework**: xUnit + FluentAssertions + NSubstitute (mocking)

### Example: BruteForceDetector unit test

```csharp
[Fact]
public async Task BruteForceDetector_ShouldAlert_WhenThresholdExceeded()
{
    // Arrange
    var redisState = new InMemoryWindowState(); // test double
    var detector = new BruteForceDetector(redisState, threshold: 5, windowSeconds: 60);
    var events = Enumerable.Range(0, 6).Select(_ => BuildAuthFailureEvent(sourceIp: "1.2.3.4"));

    // Act
    var results = new List<DetectionResult?>();
    foreach (var @event in events)
        results.Add(await detector.EvaluateAsync(@event, context, CancellationToken.None));

    // Assert
    results.Take(5).Should().AllSatisfy(r => r.Should().BeNull()); // under threshold
    results[5].Should().NotBeNull();
    results[5]!.MitreTechniques.Should().Contain("T1110.001");
}

[Fact]
public async Task BruteForceDetector_ShouldNotAlert_ForDifferentSourceIps()
{
    var redisState = new InMemoryWindowState();
    var detector = new BruteForceDetector(redisState, threshold: 5, windowSeconds: 60);

    // 5 failures from 5 different IPs = no alert
    var events = Enumerable.Range(0, 5).Select(i =>
        BuildAuthFailureEvent(sourceIp: $"1.2.3.{i}"));

    foreach (var @event in events)
    {
        var result = await detector.EvaluateAsync(@event, context, CancellationToken.None);
        result.Should().BeNull();
    }
}
```

---

## 2. Integration Tests

**Location**: `src/SentinelAI.Tests/Integration/`

**What to integration test**:
- Full event ingestion pipeline: HTTP POST → RabbitMQ → NormalizationConsumer → PostgreSQL
- Auth flow: login → refresh → logout → revoked token rejected
- Detection pipeline: event in → rule evaluation → alert persisted
- Alert deduplication: duplicate fingerprint → `deduplicated_count` incremented, no new row
- RBAC enforcement: analyst cannot access admin-only endpoints

**Infrastructure**: Use `Testcontainers` for PostgreSQL, Redis, RabbitMQ (real containers, not mocks).

**Why real containers**: SentinelAI had a prior design note that mocking DB leads to false confidence. Tests must use real infrastructure.

### Integration test setup

```csharp
public class IngestionIntegrationTests : IAsyncLifetime
{
    private PostgreSqlContainer _postgres;
    private RedisContainer _redis;
    private RabbitMqContainer _rabbitmq;
    private WebApplicationFactory<Program> _factory;

    public async Task InitializeAsync()
    {
        _postgres = new PostgreSqlBuilder().Build();
        _redis = new RedisBuilder().Build();
        _rabbitmq = new RabbitMqBuilder().Build();

        await Task.WhenAll(_postgres.StartAsync(), _redis.StartAsync(), _rabbitmq.StartAsync());

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    services.SetConnectionString("postgres", _postgres.GetConnectionString());
                    services.SetConnectionString("redis", _redis.GetConnectionString());
                    services.SetConnectionString("rabbitmq", _rabbitmq.GetConnectionString());
                });
            });
    }
}
```

### Pipeline integration test

```csharp
[Fact]
public async Task EventBatch_ShouldPersistToDatabase_AfterNormalization()
{
    // Arrange
    var agentId = await RegisterTestAgentAsync();
    var events = BuildAuthFailureEventBatch(count: 3);

    // Act
    var response = await _client.PostNdjsonAsync(
        $"/api/v1/agents/{agentId}/events", events);

    await WaitForConsumerProcessingAsync(timeout: TimeSpan.FromSeconds(10));

    // Assert
    response.StatusCode.Should().Be(HttpStatusCode.Accepted);
    var storedEvents = await _db.SecurityEvents
        .Where(e => e.AgentId == agentId)
        .ToListAsync();
    storedEvents.Should().HaveCount(3);
    storedEvents.Should().AllSatisfy(e => e.Fingerprint.Should().NotBeNullOrEmpty());
}
```

---

## 3. Architecture Tests

**Location**: `src/SentinelAI.Tests/Architecture/`

**Framework**: ArchUnitNET

**What to enforce**:
- Domain layer never references Infrastructure layer
- Application layer never references API controllers
- No bounded context references another's domain entities directly
- SharedKernel contains no classes with business logic (no if/switch/for)
- All controllers are decorated with `[Authorize]` or explicit `[AllowAnonymous]`

```csharp
[Fact]
public void DomainLayer_ShouldNotReference_InfrastructureLayer()
{
    var domainTypes = Types.InAssembly(typeof(DetectionRule).Assembly);
    var infraNamespace = "SentinelAI.Modules.Detection.Detection.Infrastructure";

    domainTypes.Should().NotHaveDependencyOn(infraNamespace);
}

[Fact]
public void BoundedContexts_ShouldNotShareDomainEntities()
{
    var detectionAssembly = typeof(DetectionRule).Assembly;
    var alertsAssembly = typeof(Alert).Assembly;

    Types.InAssembly(alertsAssembly)
        .Should().NotHaveDependencyOn(detectionAssembly.GetName().Name);
}
```

---

## 4. End-to-End Tests

**Location**: `src/SentinelAI.Tests/E2E/`

**Scope**: Key happy paths only — these are slow and should be run pre-release, not on every PR.

**Framework**: Playwright (for browser-driven UI paths), `HttpClient` for pure API paths.

**Scenarios**:
1. Agent registers → submits events → brute force alert generated → analyst sees alert in browser feed
2. Analyst logs in → views alert → acknowledges → alert status updates in real-time for other connected sessions
3. Admin creates detection rule → agent submits matching events → alert fires with new rule

---

## 5. Load Tests

**Location**: `src/SentinelAI.Tests/Load/`

**Framework**: NBomber or k6

**Scenarios**:
- 10K events/sec from 100 simulated agents for 60 seconds
- Assert: no event loss, alert backlog < 5 seconds behind
- Assert: P99 alert-to-SignalR latency < 500ms under load
- Assert: PostgreSQL query times remain < 100ms under concurrent writes

---

## Test Data Management

- Integration tests create isolated test data per test (no shared state)
- Testcontainers spin up fresh containers for each test class
- Seed data (MITRE techniques, default rules) loaded via `infra/postgres/seed.sql` in tests

---

## CI Test Execution

```
PR pipeline:
  1. dotnet build --no-restore  (fail fast on compile errors)
  2. dotnet test Unit/           (fast, no infrastructure)
  3. dotnet test Architecture/   (dependency enforcement)
  4. dotnet test Integration/    (Testcontainers, ~2 min)

Release pipeline (additional):
  5. dotnet test E2E/            (Playwright, ~5 min)
  6. k6 run load-test.js         (load test, ~3 min)
```

---

## Coverage Targets

| Layer | Target |
|-------|--------|
| Detection domain (detectors, engine) | 90% |
| Auth domain + application | 85% |
| Threat scoring | 85% |
| Ingestion pipeline | 75% |
| API controllers | 60% (thin, tested via integration) |
| Frontend components | Not required (manual testing for SOC UI) |
