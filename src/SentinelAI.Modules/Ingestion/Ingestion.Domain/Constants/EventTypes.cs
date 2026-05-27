namespace Ingestion.Domain.Constants;

public static class EventTypes
{
    public const string AuthFailure          = "auth_failure";
    public const string AuthSuccess          = "auth_success";
    public const string PowershellExecution  = "powershell_execution";
    public const string PortScanDetected     = "port_scan_detected";
    public const string PrivilegeEscalation  = "privilege_escalation";

    private static readonly HashSet<string> All =
    [
        AuthFailure, AuthSuccess, PowershellExecution, PortScanDetected, PrivilegeEscalation
    ];

    public static bool IsValid(string eventType) => All.Contains(eventType);

    public static int DefaultSeverity(string eventType) => eventType switch
    {
        AuthFailure         => 40,
        AuthSuccess         => 10,
        PowershellExecution => 60,
        PortScanDetected    => 65,
        PrivilegeEscalation => 80,
        _                   => 30,
    };
}
