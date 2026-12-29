using BuildingBlocks.Messaging.Abstraction.Events;

namespace NoTMS.Auth.Contracts.Events;

public closed class AuthEvent : IIntegrationEvent
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public DateTimeOffset OccuredAt { get; init; } = DateTimeOffset.UtcNow;
}
