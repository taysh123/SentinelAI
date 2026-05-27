using Detection.Application.Detectors;
using Detection.Domain.Context;
using Detection.Domain.Interfaces;
using Detection.Domain.ValueObjects;
using NSubstitute;

namespace SentinelAI.Tests.Unit.Detection;

public sealed class PortScanDetectorTests
{
    private readonly IWindowStateStore _store    = Substitute.For<IWindowStateStore>();
    private readonly PortScanDetector  _detector = new();

    private static EvaluatableEvent PortScan(string rawJson = """{"dest_port":22}""") =>
        new(Guid.NewGuid(), "port_scan_detected", DateTimeOffset.UtcNow, 50,
            "10.0.0.1", null, null, null, null, rawJson);

    [Fact]
    public void CanEvaluate_PortScanWithIp_ReturnsTrue()
    {
        _detector.CanEvaluate(PortScan()).Should().BeTrue();
    }

    [Fact]
    public void CanEvaluate_OtherEventType_ReturnsFalse()
    {
        var evt = new EvaluatableEvent(Guid.NewGuid(), "auth_failure",
            DateTimeOffset.UtcNow, 50, "10.0.0.1", null, null, null, null, "{}");
        _detector.CanEvaluate(evt).Should().BeFalse();
    }

    [Fact]
    public void CanEvaluate_PortScanWithoutIp_ReturnsFalse()
    {
        var evt = new EvaluatableEvent(Guid.NewGuid(), "port_scan_detected",
            DateTimeOffset.UtcNow, 50, null, null, null, null, null, "{}");
        _detector.CanEvaluate(evt).Should().BeFalse();
    }

    [Fact]
    public async Task BelowThreshold_ReturnsNull()
    {
        _store.GetHllCountAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(10L);

        var result = await _detector.EvaluateAsync(
            PortScan(), new DetectionContext(_store), default);

        result.Should().BeNull();
    }

    [Fact]
    public async Task AtThreshold_ReturnsDetectionResult()
    {
        _store.GetHllCountAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(20L);

        var result = await _detector.EvaluateAsync(
            PortScan(), new DetectionContext(_store), default);

        result.Should().NotBeNull();
        result!.RuleName.Should().Be("Port Scan Detection");
        result.MitreTechniques.Should().Contain("T1046");
    }

    [Fact]
    public async Task AboveThreshold_ReturnsDetectionResult()
    {
        _store.GetHllCountAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(50L);

        var result = await _detector.EvaluateAsync(
            PortScan(), new DetectionContext(_store), default);

        result.Should().NotBeNull();
        result!.Title.Should().Contain("50");
        result.Severity.Should().Be(65);
    }

    [Fact]
    public async Task MissingDestPort_ReturnsNull()
    {
        var result = await _detector.EvaluateAsync(
            PortScan("""{"host":"server1"}"""), new DetectionContext(_store), default);

        result.Should().BeNull();
    }
}
