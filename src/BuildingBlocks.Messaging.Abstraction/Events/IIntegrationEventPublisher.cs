namespace BuildingBlocks.Messaging.Abstraction.Events;

public interface IIntegrationEventPublisher
{
    Task Publish<TEvent>(TEvent integrationalEvent, CancellationToken token) 
        where TEvent : IIntegrationEvent;
}