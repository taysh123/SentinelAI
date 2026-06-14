namespace Incidents.Domain;

/// <summary>Incident lifecycle states. Stored as lowercase strings in the incidents table.</summary>
public static class IncidentStatus
{
    public const string Open          = "open";
    public const string Investigating = "investigating";
    public const string Resolved      = "resolved";

    public static readonly string[] All = { Open, Investigating, Resolved };

    public static bool IsValid(string? status) =>
        status is not null && All.Contains(status);
}
