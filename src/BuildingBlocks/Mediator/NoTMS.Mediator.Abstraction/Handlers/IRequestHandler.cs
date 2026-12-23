using NoTMS.Mediator.Abstraction.Requests;

namespace NoTMS.Mediator.Abstraction.Handlers;

public interface IRequestHandler<in TRequest, TResult> where TRequest : IRequest<TResult>
{
    Task<TResult> HandleAsync(TRequest request, CancellationToken cancellationToken);
}
