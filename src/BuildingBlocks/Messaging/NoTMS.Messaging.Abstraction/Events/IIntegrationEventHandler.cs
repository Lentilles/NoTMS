using BuildingBlocks.Messaging.Abstraction.Events;

namespace NoTMS.Messaging.Abstraction.Events;

public interface IIntegrationEventHandler<in TEvent> where TEvent : IIntegrationEvent
{
    Task HandleAsync(TEvent integrationEvent, CancellationToken token = default);
}
