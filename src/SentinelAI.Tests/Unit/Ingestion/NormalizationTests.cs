using Ingestion.Domain.Entities;
using Ingestion.Domain.ValueObjects;

namespace SentinelAI.Tests.Unit.Ingestion;

public sealed class NormalizationTests
{
    private static readonly Guid AgentId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    [Fact]
    public void Create_SetsAllFields()
    {
        var occurred = DateTimeOffset.UtcNow.AddMinutes(-2);
        var raw = new RawEvent(
            "auth_failure",
            occurred,
            70,
            """{"host":"server1"}""",
            "10.0.0.5",
            "bob",
            "server1",
            null,
            null);

        var evt = NormalizedEvent.Create(AgentId, raw);

        evt.AgentId.Should().Be(AgentId);
        evt.EventType.Should().Be("auth_failure");
        evt.OccurredAt.Should().Be(occurred);
        evt.IngestedAt.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(5));
        evt.Severity.Should().Be(70);
        evt.RawData.Should().Be("""{"host":"server1"}""");
        evt.Fingerprint.Should().NotBeNullOrEmpty();
        evt.SourceUser.Should().Be("bob");
        evt.SourceHost.Should().Be("server1");
    }

    [Fact]
    public void Create_ParsesValidSourceIp()
    {
        var raw = new RawEvent("auth_failure", DateTimeOffset.UtcNow, 40, "{}", "192.168.1.100");

        var evt = NormalizedEvent.Create(AgentId, raw);

        evt.SourceIp.Should().NotBeNull();
        evt.SourceIp!.ToString().Should().Be("192.168.1.100");
    }

    [Fact]
    public void Create_NullSourceIp_LeavesSourceIpNull()
    {
        var raw = new RawEvent("auth_success", DateTimeOffset.UtcNow, 10, "{}");

        var evt = NormalizedEvent.Create(AgentId, raw);

        evt.SourceIp.Should().BeNull();
    }

    [Fact]
    public void Create_InvalidSourceIp_LeavesSourceIpNull()
    {
        var raw = new RawEvent("auth_failure", DateTimeOffset.UtcNow, 40, "{}", "not-an-ip");

        var evt = NormalizedEvent.Create(AgentId, raw);

        evt.SourceIp.Should().BeNull();
    }

    [Fact]
    public void Create_FingerprintIsDeterministic()
    {
        var t   = new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);
        var raw = new RawEvent("port_scan_detected", t, 65, "{}", "10.10.0.1", "attacker");

        var e1 = NormalizedEvent.Create(AgentId, raw);
        var e2 = NormalizedEvent.Create(AgentId, raw);

        e1.Fingerprint.Should().Be(e2.Fingerprint);
    }

    [Fact]
    public void Create_EachCallGeneratesUniqueId()
    {
        var raw = new RawEvent("auth_failure", DateTimeOffset.UtcNow, 40, "{}");

        var e1 = NormalizedEvent.Create(AgentId, raw);
        var e2 = NormalizedEvent.Create(AgentId, raw);

        e1.Id.Should().NotBe(e2.Id);
    }
}
