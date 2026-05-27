namespace ThreatScoring.Domain.ValueObjects;

public sealed record ThreatScore(float Value, ScoreBreakdown Breakdown)
{
    public static ThreatScore Compute(
        int severity, float mitreFactor, float falsePositiveRate)
    {
        var raw = (severity / 100f) * mitreFactor * (1f - falsePositiveRate);
        var clamped = Math.Clamp(raw, 0f, 1f);

        return new ThreatScore(
            clamped,
            new ScoreBreakdown(severity, mitreFactor, falsePositiveRate, raw));
    }
}

public sealed record ScoreBreakdown(
    int   BaseSeverity,
    float MitreDetectabilityFactor,
    float FalsePositiveRate,
    float RawScore);
