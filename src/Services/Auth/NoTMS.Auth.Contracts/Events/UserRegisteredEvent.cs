namespace NoTMS.Auth.Contracts.Events;

public sealed class UserRegisteredEvent(Guid userId, string displayName) : AuthEvent
{
    public Guid UserId { get; } = userId;

    public string DisplayName { get; } = displayName;
}
