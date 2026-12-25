using NoTMS.Mediator.Abstraction.Handlers;
using Result;

namespace NoTMS.Gateway.Application.Auth.Login;

internal sealed class LoginCommandHandler(IAuthClient client)
    : ICommandHandler<LoginCommand, Result<AuthSession>>
{
    public Task<Result<AuthSession>> HandleAsync(LoginCommand request, CancellationToken cancellationToken)
        => client.LoginAsync(request.Email.Trim(), request.Password, cancellationToken);
}
