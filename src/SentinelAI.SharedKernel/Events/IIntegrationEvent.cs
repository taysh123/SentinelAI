namespace SentinelAI.SharedKernel.Events;

public interface IIntegrationEvent
{
    Guid Id { get; }
    DateTime OccurredAt { get; }
    string EventType { get; }
}
