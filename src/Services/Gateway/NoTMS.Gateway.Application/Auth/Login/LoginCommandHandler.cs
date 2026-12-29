using JetBrains.Annotations;
using NoTMS.Mediator.Abstraction.Handlers;

namespace NoTMS.Gateway.Application.Auth.Login;

[UsedImplicitly]
internal sealed class LoginCommandHandler(IAuthClient client)
    : ICommandHandler<LoginCommand, LoginResult>
{
    public Task<LoginResult> HandleAsync(LoginCommand request, CancellationToken cancellationToken)
        => client.LoginAsync(request.Email.Trim(), request.Password, cancellationToken);
}
