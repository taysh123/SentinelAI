using Detection.Application.Detectors;
using Detection.Domain.Context;
using Detection.Domain.Interfaces;
using Detection.Domain.ValueObjects;
using NSubstitute;

namespace SentinelAI.Tests.Unit.Detection;

public sealed class PrivilegeEscalationDetectorTests
{
    private readonly IWindowStateStore          _store    = Substitute.For<IWindowStateStore>();
    private readonly PrivilegeEscalationDetector _detector = new();

    [Fact]
    public void CanEvaluate_PrivilegeEscalation_ReturnsTrue()
    {
        var evt = new EvaluatableEvent(Guid.NewGuid(), "privilege_escalation",
            DateTimeOffset.UtcNow, 80, null, null, null, null, null, "{}");
        _detector.CanEvaluate(evt).Should().BeTrue();
    }

    [Theory]
    [InlineData("auth_failure")]
    [InlineData("auth_success")]
    [InlineData("powershell_execution")]
    [InlineData("port_scan_detected")]
    public void CanEvaluate_OtherEventType_ReturnsFalse(string eventType)
    {
        var evt = new EvaluatableEvent(Guid.NewGuid(), eventType,
            DateTimeOffset.UtcNow, 50, null, null, null, null, null, "{}");
        _detector.CanEvaluate(evt).Should().BeFalse();
    }

    [Fact]
    public async Task PrivilegeEscalationEvent_ReturnsDetectionResult()
    {
        var agentId = Guid.NewGuid();
        var evt = new EvaluatableEvent(agentId, "privilege_escalation",
            DateTimeOffset.UtcNow, 80, null, null, null, "cmd.exe", null, "{}");

        var result = await _detector.EvaluateAsync(evt, new DetectionContext(_store), default);

        result.Should().NotBeNull();
        result!.RuleName.Should().Be("Privilege Escalation");
        result.Severity.Should().Be(80);
        result.MitreTechniques.Should().Contain("T1548");
        result.AlertType.Should().Be("atomic");
        result.Title.Should().Contain(agentId.ToString());
    }

    [Fact]
    public async Task PrivilegeEscalationWithProcess_IncludesProcessInDescription()
    {
        var evt = new EvaluatableEvent(Guid.NewGuid(), "privilege_escalation",
            DateTimeOffset.UtcNow, 80, null, null, null, "cmd.exe", null, "{}");

        var result = await _detector.EvaluateAsync(evt, new DetectionContext(_store), default);

        result!.Description.Should().Contain("cmd.exe");
    }
}
