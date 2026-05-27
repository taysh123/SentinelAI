using FluentValidation;
using Ingestion.Application.DTOs;
using Ingestion.Domain.Constants;

namespace Ingestion.Application.Validators;

public sealed class RawEventValidator : AbstractValidator<IngestEventsRequest>
{
    private static readonly DateTimeOffset _maxFutureSkew = DateTimeOffset.UtcNow.AddMinutes(5);

    public RawEventValidator()
    {
        RuleFor(x => x.EventType)
            .NotEmpty()
            .Must(EventTypes.IsValid)
            .WithMessage($"event_type must be one of: {string.Join(", ", new[]
            {
                EventTypes.AuthFailure, EventTypes.AuthSuccess,
                EventTypes.PowershellExecution, EventTypes.PortScanDetected,
                EventTypes.PrivilegeEscalation
            })}");

        RuleFor(x => x.OccurredAt)
            .NotEmpty()
            .LessThanOrEqualTo(_ => DateTimeOffset.UtcNow.AddMinutes(5))
                .WithMessage("occurred_at cannot be in the future")
            .GreaterThan(_ => DateTimeOffset.UtcNow.AddDays(-30))
                .WithMessage("occurred_at cannot be older than 30 days");

        RuleFor(x => x.Severity)
            .InclusiveBetween(0, 100)
            .WithMessage("severity must be between 0 and 100");
    }
}
