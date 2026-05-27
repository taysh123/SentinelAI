using Ingestion.Domain.ValueObjects;

namespace SentinelAI.Tests.Unit.Ingestion;

public sealed class EventFingerprintTests
{
    private static readonly Guid AgentId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public void Compute_SameInputs_ProducesSameFingerprint()
    {
        var t = new DateTimeOffset(2026, 5, 15, 10, 30, 45, TimeSpan.Zero);

        var a = EventFingerprint.Compute(AgentId, "auth_failure", "10.0.0.1", "admin", null, t);
        var b = EventFingerprint.Compute(AgentId, "auth_failure", "10.0.0.1", "admin", null, t);

        a.Should().Be(b);
    }

    [Fact]
    public void Compute_WithinSameMinute_ProducesSameFingerprint()
    {
        var t1 = new DateTimeOffset(2026, 5, 15, 10, 30, 10, TimeSpan.Zero);
        var t2 = new DateTimeOffset(2026, 5, 15, 10, 30, 59, TimeSpan.Zero);

        var a = EventFingerprint.Compute(AgentId, "auth_failure", "10.0.0.1", "admin", null, t1);
        var b = EventFingerprint.Compute(AgentId, "auth_failure", "10.0.0.1", "admin", null, t2);

        a.Should().Be(b, "events within the same minute should share a fingerprint for deduplication");
    }

    [Fact]
    public void Compute_AcrossMinuteBoundary_ProducesDifferentFingerprints()
    {
        var t1 = new DateTimeOffset(2026, 5, 15, 10, 30, 59, TimeSpan.Zero);
        var t2 = new DateTimeOffset(2026, 5, 15, 10, 31, 0, TimeSpan.Zero);

        var a = EventFingerprint.Compute(AgentId, "auth_failure", "10.0.0.1", "admin", null, t1);
        var b = EventFingerprint.Compute(AgentId, "auth_failure", "10.0.0.1", "admin", null, t2);

        a.Should().NotBe(b);
    }

    [Fact]
    public void Compute_DifferentAgents_ProducesDifferentFingerprints()
    {
        var agentB = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var t      = DateTimeOffset.UtcNow;

        var a = EventFingerprint.Compute(AgentId, "auth_failure", "10.0.0.1", "admin", null, t);
        var b = EventFingerprint.Compute(agentB,  "auth_failure", "10.0.0.1", "admin", null, t);

        a.Should().NotBe(b);
    }

    [Fact]
    public void Compute_NullOptionalFields_DoesNotThrow()
    {
        var act = () => EventFingerprint.Compute(AgentId, "auth_failure", null, null, null, DateTimeOffset.UtcNow);

        act.Should().NotThrow();
    }

    [Fact]
    public void Compute_ResultIsLowercaseHex()
    {
        var result = EventFingerprint.Compute(AgentId, "auth_failure", null, null, null, DateTimeOffset.UtcNow);

        result.Should().MatchRegex("^[0-9a-f]{64}$", "fingerprint must be lowercase hex SHA-256");
    }
}
