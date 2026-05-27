using Detection.Domain.Context;
using Detection.Domain.Interfaces;
using Detection.Domain.ValueObjects;

namespace Detection.Application.Detectors;

public sealed class SuspiciousPowerShellDetector : IDetector
{
    private static readonly Guid RuleId = Guid.Parse("10000000-0000-0000-0000-000000000002");

    private static readonly string[] Patterns =
    [
        "-EncodedCommand",
        "IEX(",
        "Invoke-Expression",
        "DownloadString",
        "DownloadFile",
        "-ExecutionPolicy Bypass",
        "[Convert]::FromBase64String",
        "New-Object Net.WebClient",
        "New-Object System.Net.WebClient"
    ];

    public string DetectorId => "suspicious-powershell";

    public bool CanEvaluate(EvaluatableEvent evt) =>
        evt.EventType == "powershell_execution";

    public Task<DetectionResult?> EvaluateAsync(
        EvaluatableEvent evt, DetectionContext ctx, CancellationToken ct)
    {
        var matched = Patterns.FirstOrDefault(p =>
            evt.RawDataJson.Contains(p, StringComparison.OrdinalIgnoreCase));

        if (matched is null)
            return Task.FromResult<DetectionResult?>(null);

        return Task.FromResult<DetectionResult?>(new DetectionResult(
            RuleId,
            "Suspicious PowerShell",
            "atomic",
            $"Suspicious PowerShell execution detected on agent {evt.AgentId}",
            $"PowerShell command matched suspicious pattern: {matched}",
            75,
            ["T1059.001"],
            0.10f));
    }
}
