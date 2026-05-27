using Detection.Application.Detectors;
using Detection.Application.Orchestrator;
using Detection.Domain.Context;
using Detection.Domain.Interfaces;
using Detection.Domain.ValueObjects;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace SentinelAI.Tests.Unit.Detection;

public sealed class DetectorOrchestratorTests
{
    private readonly IWindowStateStore _store = Substitute.For<IWindowStateStore>();

    private DetectorOrchestrator Build(params IDetector[] detectors) =>
        new(detectors, _store, NullLogger<DetectorOrchestrator>.Instance);

    private static EvaluatableEvent PrivEsc() =>
        new(Guid.NewGuid(), "privilege_escalation", DateTimeOffset.UtcNow, 80,
            null, null, null, null, null, "{}");

    [Fact]
    public async Task NoDetectors_ReturnsEmptyList()
    {
        var orch   = Build();
        var result = await orch.RunAsync(PrivEsc(), default);
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task DetectorNotEligible_SkipsDetector()
    {
        var detector = Substitute.For<IDetector>();
        detector.CanEvaluate(Arg.Any<EvaluatableEvent>()).Returns(false);

        var orch   = Build(detector);
        var result = await orch.RunAsync(PrivEsc(), default);

        result.Should().BeEmpty();
        await detector.DidNotReceive()
            .EvaluateAsync(Arg.Any<EvaluatableEvent>(), Arg.Any<DetectionContext>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DetectorEligibleAndReturnsResult_IncludesInOutput()
    {
        var detection = new DetectionResult(
            Guid.NewGuid(), "Test Rule", "atomic", "Title", "Desc", 75, [], 0.0f);

        var detector = Substitute.For<IDetector>();
        detector.CanEvaluate(Arg.Any<EvaluatableEvent>()).Returns(true);
        detector.EvaluateAsync(Arg.Any<EvaluatableEvent>(), Arg.Any<DetectionContext>(), Arg.Any<CancellationToken>())
                .Returns(detection);

        var orch   = Build(detector);
        var result = await orch.RunAsync(PrivEsc(), default);

        result.Should().HaveCount(1);
        result[0].RuleName.Should().Be("Test Rule");
    }

    [Fact]
    public async Task MultipleDetectors_PartialMatch_ReturnsOnlyMatches()
    {
        var detection = new DetectionResult(
            Guid.NewGuid(), "Hit", "atomic", "T", "D", 80, [], 0.0f);

        var hit  = Substitute.For<IDetector>();
        hit.CanEvaluate(Arg.Any<EvaluatableEvent>()).Returns(true);
        hit.EvaluateAsync(Arg.Any<EvaluatableEvent>(), Arg.Any<DetectionContext>(), Arg.Any<CancellationToken>())
           .Returns(detection);

        var miss = Substitute.For<IDetector>();
        miss.CanEvaluate(Arg.Any<EvaluatableEvent>()).Returns(false);

        var orch   = Build(hit, miss);
        var result = await orch.RunAsync(PrivEsc(), default);

        result.Should().HaveCount(1);
    }

    [Fact]
    public async Task DetectorThrows_OtherDetectorsStillRun()
    {
        var detection = new DetectionResult(
            Guid.NewGuid(), "Good Detector", "atomic", "T", "D", 70, [], 0.0f);

        var bad = Substitute.For<IDetector>();
        bad.DetectorId.Returns("bad");
        bad.CanEvaluate(Arg.Any<EvaluatableEvent>()).Returns(true);
        bad.EvaluateAsync(Arg.Any<EvaluatableEvent>(), Arg.Any<DetectionContext>(), Arg.Any<CancellationToken>())
           .Returns(Task.FromException<DetectionResult?>(new InvalidOperationException("boom")));

        var good = Substitute.For<IDetector>();
        good.DetectorId.Returns("good");
        good.CanEvaluate(Arg.Any<EvaluatableEvent>()).Returns(true);
        good.EvaluateAsync(Arg.Any<EvaluatableEvent>(), Arg.Any<DetectionContext>(), Arg.Any<CancellationToken>())
            .Returns(detection);

        var orch   = Build(bad, good);
        var result = await orch.RunAsync(PrivEsc(), default);

        result.Should().HaveCount(1);
        result[0].RuleName.Should().Be("Good Detector");
    }

    [Fact]
    public async Task PrivilegeEscalationDetector_IntegrationSmoke()
    {
        var orch = new DetectorOrchestrator(
            [new PrivilegeEscalationDetector()],
            _store,
            NullLogger<DetectorOrchestrator>.Instance);

        var result = await orch.RunAsync(PrivEsc(), default);

        result.Should().HaveCount(1);
        result[0].Severity.Should().Be(80);
    }
}
