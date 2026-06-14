using Incidents.Application.DTOs;
using Incidents.Application.Repositories;
using Incidents.Application.Services;
using Incidents.Domain;
using Incidents.Domain.Entities;
using NSubstitute;
using SentinelAI.SharedKernel.Audit;

namespace SentinelAI.Tests.Unit.Incidents;

public sealed class IncidentServiceTests
{
    private readonly IIncidentRepository _repo = Substitute.For<IIncidentRepository>();
    private readonly IIncidentBroadcaster _broadcaster = Substitute.For<IIncidentBroadcaster>();
    private readonly IAuditLog _audit = Substitute.For<IAuditLog>();
    private readonly IncidentService _sut;
    private readonly Guid _actor = Guid.NewGuid();

    public IncidentServiceTests()
    {
        _sut = new IncidentService(_repo, _broadcaster, _audit);
    }

    private static IncidentDto Dto(Guid id, string status = IncidentStatus.Open) =>
        new(id, "Test", null, 70, status, null, null, 1, Array.Empty<string>(),
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null);

    [Fact]
    public async Task CreateAsync_FromAlerts_SetsSeverityAndWritesTimelineAuditAndBroadcast()
    {
        var alertId = Guid.NewGuid();
        _repo.GetMaxAlertSeverityAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>()).Returns(85);
        _repo.GetAlertMitreAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>()).Returns(new[] { "T1110" });
        _repo.GetDtoByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(ci => Dto(ci.Arg<Guid>()));

        var result = await _sut.CreateAsync(
            new CreateIncidentRequest("Brute force cluster", null, null, new[] { alertId }), _actor);

        result.Should().NotBeNull();
        await _repo.Received(1).AddAsync(Arg.Is<Incident>(i =>
            i.Severity == 85 && i.AlertIds.Contains(alertId) && i.Status == IncidentStatus.Open),
            Arg.Any<CancellationToken>());
        await _repo.Received(1).AddTimelineEntryAsync(Arg.Is<IncidentTimelineEntry>(t => t.Action == "created"), Arg.Any<CancellationToken>());
        await _audit.Received(1).WriteAsync(Arg.Is<AuditEntry>(a => a.Action == "incident_created"), Arg.Any<CancellationToken>());
        await _broadcaster.Received(1).IncidentCreatedAsync(Arg.Any<IncidentDto>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangeStatusAsync_ToResolved_SetsResolvedAtAndBroadcasts()
    {
        var incident = Incident.Create("X", null, 50);
        _repo.GetByIdAsync(incident.Id, Arg.Any<CancellationToken>()).Returns(incident);
        _repo.GetDtoByIdAsync(incident.Id, Arg.Any<CancellationToken>()).Returns(Dto(incident.Id, IncidentStatus.Resolved));

        var result = await _sut.ChangeStatusAsync(incident.Id, IncidentStatus.Resolved, _actor);

        result.Should().NotBeNull();
        incident.Status.Should().Be(IncidentStatus.Resolved);
        incident.ResolvedAt.Should().NotBeNull();
        await _repo.Received(1).AddTimelineEntryAsync(Arg.Is<IncidentTimelineEntry>(t => t.Action == "status_changed"), Arg.Any<CancellationToken>());
        await _broadcaster.Received(1).IncidentUpdatedAsync(Arg.Any<IncidentDto>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangeStatusAsync_InvalidStatus_Throws()
    {
        var act = () => _sut.ChangeStatusAsync(Guid.NewGuid(), "bogus", _actor);
        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task ChangeStatusAsync_UnknownIncident_ReturnsNull()
    {
        _repo.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Incident?)null);
        var result = await _sut.ChangeStatusAsync(Guid.NewGuid(), IncidentStatus.Investigating, _actor);
        result.Should().BeNull();
    }

    [Fact]
    public async Task AssignAsync_AppendsTimelineAndBroadcasts()
    {
        var incident = Incident.Create("X", null, 50);
        var assignee = Guid.NewGuid();
        _repo.GetByIdAsync(incident.Id, Arg.Any<CancellationToken>()).Returns(incident);
        _repo.GetDtoByIdAsync(incident.Id, Arg.Any<CancellationToken>()).Returns(Dto(incident.Id));

        await _sut.AssignAsync(incident.Id, assignee, _actor);

        incident.AssignedTo.Should().Be(assignee);
        await _repo.Received(1).AddTimelineEntryAsync(Arg.Is<IncidentTimelineEntry>(t => t.Action == "assigned"), Arg.Any<CancellationToken>());
        await _broadcaster.Received(1).IncidentUpdatedAsync(Arg.Any<IncidentDto>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddNoteAsync_AppendsNoteTimelineEntry()
    {
        var incident = Incident.Create("X", null, 50);
        _repo.GetByIdAsync(incident.Id, Arg.Any<CancellationToken>()).Returns(incident);
        _repo.GetDtoByIdAsync(incident.Id, Arg.Any<CancellationToken>()).Returns(Dto(incident.Id));

        var entry = await _sut.AddNoteAsync(incident.Id, "Investigated the source IP", _actor);

        entry.Should().NotBeNull();
        entry!.Action.Should().Be("note");
        entry.Detail.Should().Contain("Investigated the source IP");
        await _repo.Received(1).AddTimelineEntryAsync(Arg.Is<IncidentTimelineEntry>(t => t.Action == "note"), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddNoteAsync_EmptyText_Throws()
    {
        var incident = Incident.Create("X", null, 50);
        _repo.GetByIdAsync(incident.Id, Arg.Any<CancellationToken>()).Returns(incident);

        var act = () => _sut.AddNoteAsync(incident.Id, "   ", _actor);
        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task LinkAlertsAsync_ResyncsSeverityFromAlerts()
    {
        var incident = Incident.Create("X", null, 10);
        var newAlert = Guid.NewGuid();
        _repo.GetByIdAsync(incident.Id, Arg.Any<CancellationToken>()).Returns(incident);
        _repo.GetMaxAlertSeverityAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>()).Returns(95);
        _repo.GetAlertMitreAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>()).Returns(new[] { "T1059" });
        _repo.GetDtoByIdAsync(incident.Id, Arg.Any<CancellationToken>()).Returns(Dto(incident.Id));

        await _sut.LinkAlertsAsync(incident.Id, new[] { newAlert }, _actor);

        incident.AlertIds.Should().Contain(newAlert);
        incident.Severity.Should().Be(95);
        incident.MitreTechniques.Should().Contain("T1059");
        await _broadcaster.Received(1).IncidentUpdatedAsync(Arg.Any<IncidentDto>(), Arg.Any<CancellationToken>());
    }
}
