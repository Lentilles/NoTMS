using NoTMS.Auth.Validation.Login;
using NoTMS.Mediator.Abstraction.Requests;

namespace NoTMS.Gateway.Application.Auth.Login;

public sealed record LoginCommand(string Email, string Password) : ICommand<LoginResult>, ILoginRequest
{
    public override string ToString() => nameof(LoginCommand);
}
