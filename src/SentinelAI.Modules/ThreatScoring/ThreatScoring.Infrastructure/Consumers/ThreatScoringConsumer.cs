using MassTransit;
using Microsoft.Extensions.Logging;
using SentinelAI.SharedKernel.Messaging;
using ThreatScoring.Application.Repositories;
using ThreatScoring.Application.Services;

namespace ThreatScoring.Infrastructure.Consumers;

public sealed class ThreatScoringConsumer(
    ThreatScoreCalculator calculator,
    IThreatScoreRepository repository,
    ILogger<ThreatScoringConsumer> logger) : IConsumer<AlertGeneratedMessage>
{
    public async Task Consume(ConsumeContext<AlertGeneratedMessage> context)
    {
        var msg = context.Message;
        var ct  = context.CancellationToken;

        var score = calculator.Calculate(msg.Severity, msg.MitreTechniques, msg.FalsePositiveRate);

        await repository.UpdateAlertScoreAsync(msg.AlertId, score.Value, ct);

        logger.LogInformation(
            "Threat score {Score:F3} computed for alert {AlertId} (severity {Severity}, techniques {Techniques})",
            score.Value, msg.AlertId, msg.Severity, string.Join(", ", msg.MitreTechniques));
    }
}
