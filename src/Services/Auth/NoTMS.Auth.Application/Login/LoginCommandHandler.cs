using NoTMS.Auth.Application.Sessions;
using NoTMS.Mediator.Abstraction.Handlers;
using Result;

namespace NoTMS.Auth.Application.Login;

internal sealed class LoginCommandHandler(IPasswordVerifier verifier, ISessionStore sessions)
    : ICommandHandler<LoginCommand, Result<AuthSession>>
{
    public async Task<Result<AuthSession>> HandleAsync(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await verifier.VerifyAsync(request.Email.Trim(), request.Password, cancellationToken);
        if (user is null)
        {
            return new UnauthorizedError("InvalidCredentials");
        }

        return await sessions.IssueAsync(user, cancellationToken);
    }
}
