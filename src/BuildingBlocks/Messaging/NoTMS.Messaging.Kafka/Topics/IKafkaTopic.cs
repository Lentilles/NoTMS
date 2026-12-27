using BuildingBlocks.Messaging.Abstraction.Events;

namespace NoTMS.Messaging.Kafka.Topics;

public interface IKafkaTopic<TEvent>
    where TEvent : IIntegrationEvent
{
    static abstract string Name { get; }
}
