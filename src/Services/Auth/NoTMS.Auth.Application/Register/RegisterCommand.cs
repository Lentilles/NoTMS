using BuildingBlocks.Messaging.Abstraction.Events;
using JetBrains.Annotations;
using NoTMS.Auth.Contracts.Events;
using NoTMS.Auth.Validation.Register;
using NoTMS.Mediator.Abstraction.Handlers;
using NoTMS.Mediator.Abstraction.Requests;

namespace NoTMS.Auth.Application.Register;

public sealed record RegisterCommand(string FirstName, string LastName, string Email, string Password)
    : ICommand<bool>, IRegisterRequest
{
    public override string ToString() => nameof(RegisterCommand);
}

public interface IUserRegistration
{
    Task<bool> RegisterAsync(RegisterCommand request, CancellationToken cancellationToken);
}

[UsedImplicitly]
internal sealed class RegisterCommandHandler(IUserRegistration registration, IIntegrationEventPublisher eventPublisher)
    : ICommandHandler<RegisterCommand, bool>
{
    public async Task<bool> HandleAsync(RegisterCommand request, CancellationToken cancellationToken)
    {
        bool isRegistered = await registration.RegisterAsync(
            request with
            {
                FirstName = request.FirstName.Trim(),
                LastName = request.LastName.Trim(),
                Email = request.Email.Trim()
            }, cancellationToken);

        if (isRegistered)
        {
            eventPublisher.Publish(new UserRegisteredEvent())
        }

        return isRegistered;
    }
}
