using JetBrains.Annotations;
using NoTMS.Mediator.Abstraction.Handlers;
using NoTMS.Mediator.Abstraction.Requests;

namespace NoTMS.Auth.Application.Sessions;

public sealed record RefreshCommand(string RefreshToken) : ICommand<RefreshResult>
{
    public override string ToString() => nameof(RefreshCommand);
}

[UsedImplicitly]
internal sealed class RefreshCommandHandler(ISessionStore sessions) : ICommandHandler<RefreshCommand, RefreshResult>
{
    public Task<RefreshResult> HandleAsync(RefreshCommand request, CancellationToken cancellationToken)
        => sessions.RefreshAsync(request.RefreshToken, cancellationToken);
}
