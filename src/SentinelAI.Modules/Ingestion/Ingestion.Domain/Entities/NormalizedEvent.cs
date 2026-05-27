using System.Net;
using Ingestion.Domain.ValueObjects;

namespace Ingestion.Domain.Entities;

public sealed class NormalizedEvent
{
    public Guid           Id          { get; private set; }
    public Guid           AgentId     { get; private set; }
    public string         EventType   { get; private set; } = string.Empty;
    public DateTimeOffset OccurredAt  { get; private set; }
    public DateTimeOffset IngestedAt  { get; private set; }
    public int            Severity    { get; private set; }
    public string         RawData     { get; private set; } = string.Empty;
    public string?        Normalized  { get; private set; }
    public string         Fingerprint { get; private set; } = string.Empty;
    public IPAddress?     SourceIp    { get; private set; }
    public IPAddress?     DestIp      { get; private set; }
    public string?        SourceUser  { get; private set; }
    public string?        SourceHost  { get; private set; }
    public string?        ProcessName { get; private set; }

    private NormalizedEvent() { }

    public static NormalizedEvent Create(Guid agentId, RawEvent raw)
    {
        var fingerprint = EventFingerprint.Compute(
            agentId, raw.EventType, raw.SourceIp, raw.SourceUser, raw.ProcessName, raw.OccurredAt);

        return new NormalizedEvent
        {
            Id          = Guid.NewGuid(),
            AgentId     = agentId,
            EventType   = raw.EventType,
            OccurredAt  = raw.OccurredAt,
            IngestedAt  = DateTimeOffset.UtcNow,
            Severity    = raw.Severity,
            RawData     = raw.RawDataJson,
            Fingerprint = fingerprint,
            SourceIp    = IPAddress.TryParse(raw.SourceIp, out var sip) ? sip : null,
            DestIp      = IPAddress.TryParse(raw.DestIp,   out var dip) ? dip : null,
            SourceUser  = raw.SourceUser,
            SourceHost  = raw.SourceHost,
            ProcessName = raw.ProcessName,
        };
    }
}
