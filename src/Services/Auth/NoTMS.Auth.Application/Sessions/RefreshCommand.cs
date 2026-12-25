using NoTMS.Mediator.Abstraction.Handlers;
using NoTMS.Mediator.Abstraction.Requests;

namespace NoTMS.Auth.Application.Sessions;

public sealed record RefreshCommand(string RefreshToken) : ICommand<AuthSession?>
{
    public override string ToString() => nameof(RefreshCommand);
}

internal sealed class RefreshCommandHandler(ISessionStore sessions) : ICommandHandler<RefreshCommand, AuthSession?>
{
    public Task<AuthSession?> HandleAsync(RefreshCommand request, CancellationToken cancellationToken)
        => sessions.RefreshAsync(request.RefreshToken, cancellationToken);
}
