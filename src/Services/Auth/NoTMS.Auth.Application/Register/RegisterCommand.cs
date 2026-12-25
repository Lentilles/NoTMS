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

internal sealed class RegisterCommandHandler(IUserRegistration registration)
    : ICommandHandler<RegisterCommand, bool>
{
    public Task<bool> HandleAsync(RegisterCommand request, CancellationToken cancellationToken)
        => registration.RegisterAsync(request with
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email.Trim()
        }, cancellationToken);
}
