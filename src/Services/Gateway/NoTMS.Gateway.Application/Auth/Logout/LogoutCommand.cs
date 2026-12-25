using NoTMS.Mediator.Abstraction.Handlers;
using NoTMS.Mediator.Abstraction.Requests;

namespace NoTMS.Gateway.Application.Auth.Logout;

public sealed record LogoutCommand(string RefreshToken) : ICommand<bool>
{
    public override string ToString() => nameof(LogoutCommand);
}

internal sealed class LogoutCommandHandler(IAuthClient client) : ICommandHandler<LogoutCommand, bool>
{
    public async Task<bool> HandleAsync(LogoutCommand request, CancellationToken cancellationToken)
    {
        await client.LogoutAsync(request.RefreshToken, cancellationToken);
        return true;
    }
}
