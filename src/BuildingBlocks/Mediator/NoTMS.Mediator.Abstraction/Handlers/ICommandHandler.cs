using NoTMS.Mediator.Abstraction.Requests;

namespace NoTMS.Mediator.Abstraction.Handlers;

public interface ICommandHandler<in TCommand, TResult> : IRequestHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>;
