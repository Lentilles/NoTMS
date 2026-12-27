using BuildingBlocks.Messaging.Abstraction.Events;

namespace NoTMS.Messaging.Abstraction.Events;

public sealed record IntegrationTopic<TEvent>(string Name)
    where TEvent : IIntegrationEvent;
