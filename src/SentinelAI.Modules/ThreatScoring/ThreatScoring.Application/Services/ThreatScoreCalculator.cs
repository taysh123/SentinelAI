using ThreatScoring.Domain.ValueObjects;

namespace ThreatScoring.Application.Services;

public sealed class ThreatScoreCalculator
{
    // Detectability factors per MITRE technique (inverse: harder to detect = higher score)
    private static readonly Dictionary<string, float> MitreFactors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["T1059.001"] = 0.60f,  // PowerShell — commonly monitored
        ["T1059.003"] = 0.55f,  // Windows Command Shell
        ["T1078"]     = 0.90f,  // Valid Accounts — hard to detect
        ["T1078.003"] = 0.85f,  // Local Accounts
        ["T1110.001"] = 0.80f,  // Brute Force: Password Guessing
        ["T1110.003"] = 0.70f,  // Password Spraying
        ["T1046"]     = 0.75f,  // Network Service Discovery
        ["T1548"]     = 0.65f,  // Abuse Elevation Control
        ["T1218"]     = 0.70f,  // System Binary Proxy Execution
        ["T1218.005"] = 0.75f,  // Mshta
        ["T1218.010"] = 0.72f,  // Regsvr32
        ["T1071"]     = 0.80f,  // Application Layer Protocol
        ["T1486"]     = 0.55f,  // Data Encrypted for Impact
        ["T1530"]     = 0.55f,  // Data from Cloud Storage
    };

    private const float DefaultMitreFactor = 0.65f;

    public ThreatScore Calculate(int severity, string[] mitreTechniques, float falsePositiveRate)
    {
        var mitreFactor = mitreTechniques.Length > 0
            ? mitreTechniques.Select(t =>
                MitreFactors.TryGetValue(t, out var f) ? f : DefaultMitreFactor).Average()
            : DefaultMitreFactor;

        return ThreatScore.Compute(severity, (float)mitreFactor, falsePositiveRate);
    }
}
