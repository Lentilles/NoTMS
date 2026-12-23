using NoTMS.Mediator.Abstraction.Requests;

namespace NoTMS.Mediator.Abstraction.Handlers;

public interface IQueryHandler<in TQuery, TResult> : IRequestHandler<TQuery, TResult>
    where TQuery : IQuery<TResult>;
