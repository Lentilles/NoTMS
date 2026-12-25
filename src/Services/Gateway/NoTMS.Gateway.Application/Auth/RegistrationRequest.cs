using NoTMS.Auth.Validation.Register;
using NoTMS.Mediator.Abstraction.Handlers;
using NoTMS.Mediator.Abstraction.Requests;

namespace NoTMS.Gateway.Application.Auth;

public sealed record RegistrationRequest(string FirstName, string LastName, string Email, string Password)
    : ICommand<bool>, IRegisterRequest
{
    public override string ToString() => nameof(RegistrationRequest);
}

internal sealed class RegistrationRequestHandler(IAuthClient client)
    : ICommandHandler<RegistrationRequest, bool>
{
    public Task<bool> HandleAsync(RegistrationRequest request, CancellationToken cancellationToken)
        => client.RegisterAsync(request, cancellationToken);
}
