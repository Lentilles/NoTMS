using BuildingBlocks.Messaging.Abstraction.Events;
using Wolverine;

namespace BuildingBlocks.Messaging.Kafka.Events;

public sealed class KafkaIntegrationEventPublisher(IMessageBus messageBus) : IIntegrationEventPublisher
{
    public async Task Publish<TEvent>(TEvent integrationalEvent, CancellationToken token) where TEvent : IIntegrationEvent
    {
        token.ThrowIfCancellationRequested();
        
        await messageBus.PublishAsync(integrationalEvent, options: new DeliveryOptions
        {
            TenantId = integrationalEvent is ITenantIntegrationEvent tenantEvent 
                ? tenantEvent.TenantId.ToString()
                : null
        });
    }
}