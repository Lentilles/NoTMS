using NoTMS.Mediator.Abstraction.Handlers;
using NoTMS.Mediator.Abstraction.Requests;

namespace NoTMS.Auth.Application.Sessions;

public sealed record LogoutCommand(string RefreshToken) : ICommand<bool>
{
    public override string ToString() => nameof(LogoutCommand);
}

internal sealed class LogoutCommandHandler(ISessionStore sessions) : ICommandHandler<LogoutCommand, bool>
{
    public Task<bool> HandleAsync(LogoutCommand request, CancellationToken cancellationToken)
        => sessions.RevokeAsync(request.RefreshToken, cancellationToken);
}
