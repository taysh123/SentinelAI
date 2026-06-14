using Incidents.Application.DTOs;
using Incidents.Application.Services;
using Incidents.Infrastructure.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace Incidents.Infrastructure.Services;

/// <summary>SignalR implementation of the incident broadcaster (mirrors the alert stream).</summary>
internal sealed class IncidentBroadcaster(IHubContext<IncidentHub> hub) : IIncidentBroadcaster
{
    public Task IncidentCreatedAsync(IncidentDto incident, CancellationToken ct = default) =>
        hub.Clients.Group(IncidentHub.GroupAll).SendAsync("IncidentCreated", incident, ct);

    public Task IncidentUpdatedAsync(IncidentDto incident, CancellationToken ct = default) =>
        hub.Clients.Group(IncidentHub.GroupAll).SendAsync("IncidentUpdated", incident, ct);
}
