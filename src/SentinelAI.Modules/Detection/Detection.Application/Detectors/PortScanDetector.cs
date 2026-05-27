using System.Text.Json;
using Detection.Domain.Context;
using Detection.Domain.Interfaces;
using Detection.Domain.ValueObjects;

namespace Detection.Application.Detectors;

public sealed class PortScanDetector : IDetector
{
    private const int  Threshold     = 20;
    private const int  WindowSeconds = 60;
    private static readonly Guid RuleId = Guid.Parse("10000000-0000-0000-0000-000000000003");

    public string DetectorId => "port-scan-detection";

    public bool CanEvaluate(EvaluatableEvent evt) =>
        evt.EventType == "port_scan_detected" && evt.SourceIp is not null;

    public async Task<DetectionResult?> EvaluateAsync(
        EvaluatableEvent evt, DetectionContext ctx, CancellationToken ct)
    {
        var destPort = ExtractDestPort(evt.RawDataJson);
        if (destPort is null)
            return null;

        var bucket = evt.OccurredAt.ToUnixTimeSeconds() / WindowSeconds;
        var key    = $"detection:ps:{evt.SourceIp}:{bucket}";

        await ctx.WindowStore.AddToHllAsync(key, destPort, TimeSpan.FromSeconds(WindowSeconds * 2), ct);
        var distinctPorts = await ctx.WindowStore.GetHllCountAsync(key, ct);

        if (distinctPorts < Threshold)
            return null;

        return new DetectionResult(
            RuleId,
            "Port Scan Detection",
            "temporal",
            $"Port scan detected from {evt.SourceIp} ({distinctPorts} distinct ports in 60s)",
            $"Source IP {evt.SourceIp} probed {distinctPorts} distinct ports within the detection window.",
            65,
            ["T1046"],
            0.08f);
    }

    private static string? ExtractDestPort(string rawJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(rawJson);
            if (doc.RootElement.TryGetProperty("dest_port", out var portEl))
                return portEl.GetRawText();
            if (doc.RootElement.TryGetProperty("destination_port", out var dp))
                return dp.GetRawText();
        }
        catch { }
        return null;
    }
}
