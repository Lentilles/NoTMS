using BuildingBlocks.Messaging.Abstraction.Events;
using JetBrains.Annotations;
using NoTMS.Auth.Contracts.Events;
using NoTMS.Auth.Validation.Register;
using NoTMS.Mediator.Abstraction.Handlers;
using NoTMS.Mediator.Abstraction.Requests;

namespace NoTMS.Auth.Application.Register;

public sealed record RegisterCommand(string FirstName, string LastName, string Email, string Password)
    : ITransactionalCommand<UserRegistrationResult>, IRegisterRequest
{
    public static bool ShouldCommit(UserRegistrationResult result) => result is UserRegistered;

    public override string ToString() => nameof(RegisterCommand);
}

public interface IUserRegistration
{
    Task<UserRegistrationResult> RegisterAsync(RegisterCommand request, CancellationToken cancellationToken);
}

[UsedImplicitly]
internal sealed class RegisterCommandHandler(IUserRegistration registration, IIntegrationEventPublisher eventPublisher)
    : ICommandHandler<RegisterCommand, UserRegistrationResult>
{
    public async Task<UserRegistrationResult> HandleAsync(RegisterCommand request, CancellationToken cancellationToken)
    {
        request = request with
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email.Trim()
        };

        var result = await registration.RegisterAsync(request, cancellationToken);
        if (result is UserRegistered registered)
        {
            await eventPublisher.Publish(
                new UserRegisteredEvent(registered.UserId, $"{request.FirstName} {request.LastName}"),
                cancellationToken);
        }

        return result;
    }
}
