using Incidents.Application.DTOs;

namespace Incidents.Application.Services;

/// <summary>
/// Pushes incident changes to connected clients in real time. Implemented in Infrastructure over
/// SignalR so the Application layer stays transport-agnostic (mirrors the alert stream).
/// </summary>
public interface IIncidentBroadcaster
{
    Task IncidentCreatedAsync(IncidentDto incident, CancellationToken ct = default);
    Task IncidentUpdatedAsync(IncidentDto incident, CancellationToken ct = default);
}
