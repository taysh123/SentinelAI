using Detection.Application.Detectors;
using Detection.Domain.Context;
using Detection.Domain.Interfaces;
using Detection.Domain.ValueObjects;
using NSubstitute;

namespace SentinelAI.Tests.Unit.Detection;

public sealed class BruteForceDetectorTests
{
    private readonly IWindowStateStore  _store    = Substitute.For<IWindowStateStore>();
    private readonly BruteForceDetector _detector = new();

    private static EvaluatableEvent AuthFailure(string sourceIp = "10.0.0.1") =>
        new(Guid.NewGuid(), "auth_failure", DateTimeOffset.UtcNow, 50,
            sourceIp, null, null, null, null, "{}");

    [Fact]
    public void CanEvaluate_AuthFailureWithIp_ReturnsTrue()
    {
        _detector.CanEvaluate(AuthFailure()).Should().BeTrue();
    }

    [Fact]
    public void CanEvaluate_AuthSuccess_ReturnsFalse()
    {
        var evt = new EvaluatableEvent(Guid.NewGuid(), "auth_success",
            DateTimeOffset.UtcNow, 10, "10.0.0.1", null, null, null, null, "{}");
        _detector.CanEvaluate(evt).Should().BeFalse();
    }

    [Fact]
    public void CanEvaluate_AuthFailureWithoutIp_ReturnsFalse()
    {
        var evt = new EvaluatableEvent(Guid.NewGuid(), "auth_failure",
            DateTimeOffset.UtcNow, 50, null, null, null, null, null, "{}");
        _detector.CanEvaluate(evt).Should().BeFalse();
    }

    [Fact]
    public async Task BelowThreshold_ReturnsNull()
    {
        _store.IncrementAsync(Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>())
              .Returns(3L);
        _store.GetWindowCountAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
              .Returns(4L);

        var result = await _detector.EvaluateAsync(
            AuthFailure(), new DetectionContext(_store), default);

        result.Should().BeNull();
    }

    [Fact]
    public async Task AtThreshold_ReturnsDetectionResult()
    {
        _store.IncrementAsync(Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>())
              .Returns(5L);
        _store.GetWindowCountAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
              .Returns(5L);

        var result = await _detector.EvaluateAsync(
            AuthFailure(), new DetectionContext(_store), default);

        result.Should().NotBeNull();
        result!.RuleName.Should().Be("Brute Force Login");
        result.MitreTechniques.Should().Contain("T1110.001");
    }

    [Fact]
    public async Task AboveThreshold_ReturnsDetectionResult()
    {
        _store.IncrementAsync(Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>())
              .Returns(10L);
        _store.GetWindowCountAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
              .Returns(10L);

        var result = await _detector.EvaluateAsync(
            AuthFailure("192.168.1.5"), new DetectionContext(_store), default);

        result.Should().NotBeNull();
        result!.Title.Should().Contain("192.168.1.5");
        result.Severity.Should().Be(70);
    }
}
