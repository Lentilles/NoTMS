using NoTMS.Auth.Application.Sessions;
using NoTMS.Auth.Validation.Login;
using NoTMS.Mediator.Abstraction.Requests;
using Result;

namespace NoTMS.Auth.Application.Login;

public sealed record LoginCommand(string Email, string Password) : ICommand<Result<AuthSession>>, ILoginRequest
{
    public override string ToString() => nameof(LoginCommand);
}
