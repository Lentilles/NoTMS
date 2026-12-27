using BuildingBlocks.Messaging.Abstraction.Events;

namespace NoTMS.Auth.Contracts.Events;

public closed class AuthEvent : IIntegrationEvent
{
    public Guid Id { get; } = Guid.CreateVersion7();
    public DateTimeOffset OccuredAt { get; } = DateTimeOffset.UtcNow;
}
