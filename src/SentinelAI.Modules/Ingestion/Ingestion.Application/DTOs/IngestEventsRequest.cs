using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ingestion.Application.DTOs;

public sealed record IngestEventsRequest(
    [property: JsonPropertyName("event_type")]   string      EventType,
    [property: JsonPropertyName("occurred_at")]  DateTimeOffset OccurredAt,
    [property: JsonPropertyName("severity")]     int         Severity,
    [property: JsonPropertyName("raw_data")]     JsonElement RawData,
    [property: JsonPropertyName("source_ip")]    string?     SourceIp,
    [property: JsonPropertyName("source_user")]  string?     SourceUser,
    [property: JsonPropertyName("source_host")]  string?     SourceHost,
    [property: JsonPropertyName("process_name")] string?     ProcessName,
    [property: JsonPropertyName("dest_ip")]      string?     DestIp
);
