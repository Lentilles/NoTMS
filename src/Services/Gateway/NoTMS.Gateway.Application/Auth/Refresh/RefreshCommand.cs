using JetBrains.Annotations;
using NoTMS.Mediator.Abstraction.Handlers;
using NoTMS.Mediator.Abstraction.Requests;

namespace NoTMS.Gateway.Application.Auth.Refresh;

public sealed record RefreshCommand(string RefreshToken) : ICommand<RefreshResult>
{
    public override string ToString() => nameof(RefreshCommand);
}

[UsedImplicitly]
internal sealed class RefreshCommandHandler(IAuthClient client) : ICommandHandler<RefreshCommand, RefreshResult>
{
    public Task<RefreshResult> HandleAsync(RefreshCommand request, CancellationToken cancellationToken)
        => client.RefreshAsync(request.RefreshToken, cancellationToken);
}
