using System.Security.Cryptography;
using System.Text;

namespace Ingestion.Domain.ValueObjects;

public static class EventFingerprint
{
    public static string Compute(
        Guid agentId,
        string eventType,
        string? sourceIp,
        string? sourceUser,
        string? processName,
        DateTimeOffset occurredAt)
    {
        var minuteFloor = occurredAt.ToUnixTimeSeconds() / 60;
        var input = $"{agentId}|{eventType}|{sourceIp ?? ""}|{sourceUser ?? ""}|{processName ?? ""}|{minuteFloor}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
