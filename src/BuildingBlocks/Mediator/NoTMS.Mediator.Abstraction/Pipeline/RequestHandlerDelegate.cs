namespace NoTMS.Mediator.Abstraction.Pipeline;

public delegate Task<TResult> RequestHandlerDelegate<TResult>(CancellationToken cancellationToken);
