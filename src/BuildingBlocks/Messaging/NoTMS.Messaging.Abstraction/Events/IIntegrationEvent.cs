namespace BuildingBlocks.Messaging.Abstraction.Events;

public interface IIntegrationEvent
{
    Guid Id { get; }
    
    DateTimeOffset OccuredAt { get; }    
}