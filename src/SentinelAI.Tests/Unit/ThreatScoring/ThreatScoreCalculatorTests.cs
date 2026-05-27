using ThreatScoring.Application.Services;

namespace SentinelAI.Tests.Unit.ThreatScoring;

public sealed class ThreatScoreCalculatorTests
{
    private readonly ThreatScoreCalculator _calculator = new();

    [Fact]
    public void Score_IsClampedBetweenZeroAndOne()
    {
        var score = _calculator.Calculate(100, ["T1110.001"], 0.0f);
        score.Value.Should().BeInRange(0f, 1f);
    }

    [Fact]
    public void ZeroSeverity_ProducesZeroScore()
    {
        var score = _calculator.Calculate(0, ["T1110.001"], 0.0f);
        score.Value.Should().Be(0f);
    }

    [Fact]
    public void MaxSeverityNoFpRate_ProducesHighScore()
    {
        var score = _calculator.Calculate(100, ["T1078"], 0.0f);
        score.Value.Should().BeGreaterThan(0.8f);
    }

    [Fact]
    public void HighFalsePositiveRate_ReducesScore()
    {
        var scoreNoFp   = _calculator.Calculate(80, ["T1059.001"], 0.0f);
        var scoreHighFp = _calculator.Calculate(80, ["T1059.001"], 0.9f);

        scoreHighFp.Value.Should().BeLessThan(scoreNoFp.Value);
    }

    [Fact]
    public void KnownMitreTechnique_UsesTableFactor()
    {
        // T1078 (Valid Accounts) has factor 0.90 — score should be higher than T1059 (0.60)
        var scoreLow  = _calculator.Calculate(70, ["T1059.001"], 0.0f);
        var scoreHigh = _calculator.Calculate(70, ["T1078"],     0.0f);

        scoreHigh.Value.Should().BeGreaterThan(scoreLow.Value);
    }

    [Fact]
    public void UnknownTechnique_UsesDefaultFactor()
    {
        var score = _calculator.Calculate(50, ["T9999.999"], 0.0f);
        score.Value.Should().BeInRange(0f, 1f);
        score.Value.Should().BeGreaterThan(0f);
    }

    [Fact]
    public void MultipleTechniques_AveragesFactor()
    {
        // T1059.001=0.60, T1078=0.90 → avg 0.75
        var score = _calculator.Calculate(100, ["T1059.001", "T1078"], 0.0f);
        score.Value.Should().BeApproximately(0.75f, 0.001f);
    }

    [Fact]
    public void EmptyTechniques_UsesDefaultFactor()
    {
        var score = _calculator.Calculate(50, [], 0.0f);
        score.Value.Should().BeGreaterThan(0f);
    }

    [Fact]
    public void Breakdown_ContainsInputValues()
    {
        var score = _calculator.Calculate(60, ["T1046"], 0.05f);

        score.Breakdown.BaseSeverity.Should().Be(60);
        score.Breakdown.FalsePositiveRate.Should().BeApproximately(0.05f, 0.001f);
    }

    [Fact]
    public void Formula_MatchesExpectedValue()
    {
        // severity=80, T1110.001 factor=0.80, fp=0.05
        // expected = (80/100) * 0.80 * (1-0.05) = 0.80 * 0.80 * 0.95 = 0.608
        var score = _calculator.Calculate(80, ["T1110.001"], 0.05f);
        score.Value.Should().BeApproximately(0.608f, 0.001f);
    }
}
