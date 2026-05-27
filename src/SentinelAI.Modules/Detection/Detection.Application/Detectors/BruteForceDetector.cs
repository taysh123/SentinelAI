using Detection.Domain.Context;
using Detection.Domain.Interfaces;
using Detection.Domain.ValueObjects;

namespace Detection.Application.Detectors;

public sealed class BruteForceDetector : IDetector
{
    private const int  Threshold     = 5;
    private const int  WindowSeconds = 60;
    private static readonly Guid RuleId = Guid.Parse("10000000-0000-0000-0000-000000000001");

    public string DetectorId => "brute-force-login";

    public bool CanEvaluate(EvaluatableEvent evt) =>
        evt.EventType == "auth_failure" && evt.SourceIp is not null;

    public async Task<DetectionResult?> EvaluateAsync(
        EvaluatableEvent evt, DetectionContext ctx, CancellationToken ct)
    {
        var bucket  = BucketKey(evt.OccurredAt);
        var prevKey = $"detection:bf:{evt.SourceIp}:{bucket - 1}";
        var currKey = $"detection:bf:{evt.SourceIp}:{bucket}";

        await ctx.WindowStore.IncrementAsync(currKey, TimeSpan.FromSeconds(WindowSeconds * 2), ct);
        var count = await ctx.WindowStore.GetWindowCountAsync(currKey, prevKey, ct);

        if (count < Threshold)
            return null;

        return new DetectionResult(
            RuleId,
            "Brute Force Login",
            "temporal",
            $"Brute force login detected from {evt.SourceIp} ({count} failures in 60s)",
            $"Source IP {evt.SourceIp} exceeded {Threshold} authentication failures within the detection window.",
            70,
            ["T1110.001"],
            0.05f);
    }

    private static long BucketKey(DateTimeOffset t) =>
        t.ToUnixTimeSeconds() / WindowSeconds;
}
