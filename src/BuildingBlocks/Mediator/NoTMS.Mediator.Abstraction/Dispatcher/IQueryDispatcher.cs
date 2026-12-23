using NoTMS.Mediator.Abstraction.Requests;

namespace NoTMS.Mediator.Abstraction.Dispatcher;

public interface IQueryDispatcher
{
    Task<TResult> QueryAsync<TResult>(IQuery<TResult> query, CancellationToken cancellationToken = default);
}
