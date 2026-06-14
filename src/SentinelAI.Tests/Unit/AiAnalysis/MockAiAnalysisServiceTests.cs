using AiAnalysis.Application.DTOs;
using AiAnalysis.Application.Services;
using AiAnalysis.Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace SentinelAI.Tests.Unit.AiAnalysis;

public sealed class MockAiAnalysisServiceTests
{
    private readonly IAiModeService _aiMode = Substitute.For<IAiModeService>();

    private MockAiAnalysisService CreateSut(bool aiEnabled)
    {
        _aiMode.IsEnabledAsync(Arg.Any<CancellationToken>()).Returns(aiEnabled);
        return new MockAiAnalysisService(_aiMode, NullLogger<MockAiAnalysisService>.Instance);
    }

    private static AlertAnalysisContext SampleContext(
        string[]? mitre = null,
        string?   sourceIp = "203.0.113.5",
        string?   sourceUser = "jdoe",
        int       severity = 75,
        int       dedupCount = 1) =>
        new(
            Title:             "Brute Force Login",
            Description:       "5 failed logins in 60s",
            Severity:          severity,
            MitreTechniques:   mitre ?? new[] { "T1110.001" },
            SourceIp:          sourceIp,
            SourceUser:        sourceUser,
            ThreatScore:       82f,
            DeduplicatedCount: dedupCount);

    [Fact]
    public async Task ExplainAlertAsync_AiModeOff_ReturnsNull()
    {
        var sut = CreateSut(aiEnabled: false);

        var result = await sut.ExplainAlertAsync(SampleContext());

        result.Should().BeNull();
    }

    [Fact]
    public async Task ExplainAlertAsync_AiModeOn_PopulatesAllFiveSections()
    {
        var sut = CreateSut(aiEnabled: true);

        var result = await sut.ExplainAlertAsync(SampleContext());

        result.Should().NotBeNull();
        result!.Summary.Should().NotBeNullOrWhiteSpace();
        result.RiskAssessment.Should().NotBeNullOrWhiteSpace();
        result.MitreMapping.Should().NotBeNullOrWhiteSpace();
        result.RecommendedActions.Should().NotBeEmpty();
        result.InvestigationSteps.Should().NotBeEmpty();
    }

    [Fact]
    public async Task ExplainAlertAsync_ReflectsContextIpUserAndTechniques()
    {
        var sut = CreateSut(aiEnabled: true);

        var result = await sut.ExplainAlertAsync(
            SampleContext(mitre: new[] { "T1059.001" }, sourceIp: "198.51.100.9", sourceUser: "admin"));

        result.Should().NotBeNull();
        result!.MitreMapping.Should().Contain("T1059.001");
        string.Join(" ", result.RecommendedActions).Should().Contain("198.51.100.9");
        string.Join(" ", result.InvestigationSteps).Should().Contain("admin");
    }

    [Fact]
    public async Task ExplainAlertAsync_NoTechniques_StatesNoneMapped()
    {
        var sut = CreateSut(aiEnabled: true);

        var result = await sut.ExplainAlertAsync(SampleContext(mitre: Array.Empty<string>()));

        result!.MitreMapping.Should().Contain("No MITRE");
    }

    [Fact]
    public async Task ExplainAlertAsync_HighDedupCount_MentionsRecurrence()
    {
        var sut = CreateSut(aiEnabled: true);

        var result = await sut.ExplainAlertAsync(SampleContext(dedupCount: 12));

        result!.RiskAssessment.Should().Contain("12");
    }
}
