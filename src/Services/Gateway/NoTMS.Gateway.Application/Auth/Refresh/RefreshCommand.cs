using NoTMS.Mediator.Abstraction.Handlers;
using NoTMS.Mediator.Abstraction.Requests;
using Result;

namespace NoTMS.Gateway.Application.Auth.Refresh;

public sealed record RefreshCommand(string RefreshToken) : ICommand<Result<AuthSession>>
{
    public override string ToString() => nameof(RefreshCommand);
}

internal sealed class RefreshCommandHandler(IAuthClient client) : ICommandHandler<RefreshCommand, Result<AuthSession>>
{
    public Task<Result<AuthSession>> HandleAsync(RefreshCommand request, CancellationToken cancellationToken)
        => client.RefreshAsync(request.RefreshToken, cancellationToken);
}
