using BuildingBlocks.Messaging.Abstraction.Events;
using NoTMS.Messaging.Kafka.Topics;
using Wolverine;
using Wolverine.Kafka;

namespace NoTMS.Messaging.Kafka.Extensions;

public static class WolverineOptionsExtensions
{
    extension(WolverineOptions options)
    {
        public void PublishToKafka<TEvent, TTopic>()
            where TEvent : IIntegrationEvent
            where TTopic : IKafkaTopic<TEvent> =>
                options.PublishMessage<TEvent>()
                    .ToKafkaTopic(TTopic.Name)
                    .UseDurableOutbox();
    }
}
