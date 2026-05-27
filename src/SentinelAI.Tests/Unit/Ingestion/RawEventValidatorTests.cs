using System.Text.Json;
using FluentValidation.TestHelper;
using Ingestion.Application.DTOs;
using Ingestion.Application.Validators;

namespace SentinelAI.Tests.Unit.Ingestion;

public sealed class RawEventValidatorTests
{
    private readonly RawEventValidator _validator = new();

    private static IngestEventsRequest Valid() => new(
        EventType:   "auth_failure",
        OccurredAt:  DateTimeOffset.UtcNow.AddSeconds(-10),
        Severity:    50,
        RawData:     JsonSerializer.Deserialize<JsonElement>("""{"host":"server1"}"""),
        SourceIp:    null,
        SourceUser:  null,
        SourceHost:  null,
        ProcessName: null,
        DestIp:      null);

    [Fact]
    public void ValidRequest_PassesValidation()
    {
        var result = _validator.TestValidate(Valid());
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("auth_failure")]
    [InlineData("auth_success")]
    [InlineData("powershell_execution")]
    [InlineData("port_scan_detected")]
    [InlineData("privilege_escalation")]
    public void AllMvpEventTypes_AreValid(string eventType)
    {
        var req    = Valid() with { EventType = eventType };
        var result = _validator.TestValidate(req);
        result.ShouldNotHaveValidationErrorFor(x => x.EventType);
    }

    [Theory]
    [InlineData("unknown_type")]
    [InlineData("")]
    [InlineData("PROCESS_CREATION")]
    public void InvalidEventType_FailsValidation(string eventType)
    {
        var req    = Valid() with { EventType = eventType };
        var result = _validator.TestValidate(req);
        result.ShouldHaveValidationErrorFor(x => x.EventType);
    }

    [Fact]
    public void FutureOccurredAt_FailsValidation()
    {
        var req    = Valid() with { OccurredAt = DateTimeOffset.UtcNow.AddHours(1) };
        var result = _validator.TestValidate(req);
        result.ShouldHaveValidationErrorFor(x => x.OccurredAt);
    }

    [Fact]
    public void OldOccurredAt_FailsValidation()
    {
        var req    = Valid() with { OccurredAt = DateTimeOffset.UtcNow.AddDays(-31) };
        var result = _validator.TestValidate(req);
        result.ShouldHaveValidationErrorFor(x => x.OccurredAt);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void OutOfRangeSeverity_FailsValidation(int severity)
    {
        var req    = Valid() with { Severity = severity };
        var result = _validator.TestValidate(req);
        result.ShouldHaveValidationErrorFor(x => x.Severity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(50)]
    [InlineData(100)]
    public void ValidSeverity_PassesValidation(int severity)
    {
        var req    = Valid() with { Severity = severity };
        var result = _validator.TestValidate(req);
        result.ShouldNotHaveValidationErrorFor(x => x.Severity);
    }
}
