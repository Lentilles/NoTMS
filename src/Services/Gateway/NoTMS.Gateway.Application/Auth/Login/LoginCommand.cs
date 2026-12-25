using NoTMS.Auth.Validation.Login;
using NoTMS.Mediator.Abstraction.Requests;
using Result;

namespace NoTMS.Gateway.Application.Auth.Login;

public sealed record LoginCommand(string Email, string Password) : ICommand<Result<AuthSession>>, ILoginRequest
{
    public override string ToString() => nameof(LoginCommand);
}
