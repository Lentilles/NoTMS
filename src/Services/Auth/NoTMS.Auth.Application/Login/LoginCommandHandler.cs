using JetBrains.Annotations;
using NoTMS.Auth.Application.Sessions;
using NoTMS.Libraries.Exceptions;
using NoTMS.Mediator.Abstraction.Handlers;

namespace NoTMS.Auth.Application.Login;

[UsedImplicitly]
internal sealed class LoginCommandHandler(IPasswordVerifier verifier, ISessionStore sessions)
    : ICommandHandler<LoginCommand, LoginResult>
{
    public async Task<LoginResult> HandleAsync(LoginCommand request, CancellationToken cancellationToken)
    {
        var result = await verifier.VerifyAsync(request.Email.Trim(), request.Password, cancellationToken);
        return result switch
        {
            VerifiedUser user => await sessions.IssueAsync(user, cancellationToken),
            InvalidCredentials invalid => invalid,
            UserBlocked blocked => blocked,
            null => throw UninitializedUnionException.For<CredentialVerificationResult>()
        };
    }
}
