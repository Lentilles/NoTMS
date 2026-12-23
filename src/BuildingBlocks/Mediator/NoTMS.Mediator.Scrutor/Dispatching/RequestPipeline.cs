using NoTMS.Mediator.Abstraction.Pipeline;
using NoTMS.Mediator.Abstraction.Requests;

namespace NoTMS.Mediator.Scrutor.Dispatching;

public sealed class RequestPipeline<TRequest, TResult>(IEnumerable<IPipelineBehavior<TRequest, TResult>> behaviors)
    where TRequest : IRequest<TResult>
{
    public Task<TResult> ExecuteAsync(TRequest request, RequestHandlerDelegate<TResult> handler, CancellationToken cancellationToken)
    {
        var pipeline = handler;
        foreach (var behavior in behaviors.Reverse())
        {
            var next = pipeline;
            pipeline = ct => behavior.HandleAsync(request, next, ct);
        }

        return pipeline(cancellationToken);
    }
}
