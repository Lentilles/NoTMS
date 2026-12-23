using NoTMS.Mediator.Abstraction.Requests;

namespace NoTMS.Mediator.Abstraction.Dispatcher;

public interface ICommandDispatcher
{
    Task<TResult> SendAsync<TResult>(ICommand<TResult> command, CancellationToken cancellationToken = default);
}
