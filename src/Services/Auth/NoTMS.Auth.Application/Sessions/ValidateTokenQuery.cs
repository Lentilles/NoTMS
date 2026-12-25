using JetBrains.Annotations;
using NoTMS.Mediator.Abstraction.Handlers;
using NoTMS.Mediator.Abstraction.Requests;

namespace NoTMS.Auth.Application.Sessions;

public sealed record ValidateTokenQuery(string AccessToken) : IQuery<AuthenticatedUser?>
{
    public override string ToString() => nameof(ValidateTokenQuery);
}

[UsedImplicitly]
internal sealed class ValidateTokenQueryHandler(ISessionStore sessions)
    : IQueryHandler<ValidateTokenQuery, AuthenticatedUser?>
{
    public Task<AuthenticatedUser?> HandleAsync(ValidateTokenQuery request, CancellationToken cancellationToken)
        => sessions.ValidateAsync(request.AccessToken, cancellationToken);
}
