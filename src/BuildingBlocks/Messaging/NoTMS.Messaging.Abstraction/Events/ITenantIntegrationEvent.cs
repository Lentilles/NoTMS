namespace BuildingBlocks.Messaging.Abstraction.Events;

public interface ITenantIntegrationEvent : IIntegrationEvent
{
    Guid TenantId { get; }
}