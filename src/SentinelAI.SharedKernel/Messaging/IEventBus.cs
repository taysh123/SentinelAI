using SentinelAI.SharedKernel.Events;

namespace SentinelAI.SharedKernel.Messaging;

public interface IEventBus
{
    Task PublishAsync<T>(T integrationEvent, CancellationToken cancellationToken = default)
        where T : IIntegrationEvent;
}
