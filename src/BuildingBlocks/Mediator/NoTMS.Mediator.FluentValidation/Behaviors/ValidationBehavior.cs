using FluentValidation;
using FluentValidation.Results;
using NoTMS.Mediator.Abstraction.Pipeline;
using NoTMS.Mediator.Abstraction.Requests;

namespace NoTMS.Mediator.FluentValidation.Behaviors;

public sealed class ValidationBehavior<TRequest, TResult>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResult> where TRequest : IRequest<TResult>
{
    public async Task<TResult> HandleAsync(TRequest request, RequestHandlerDelegate<TResult> nextBehavior, CancellationToken cancellationToken)
    {
        var failures = new List<ValidationFailure>();
        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(request, cancellationToken);
            failures.AddRange(result.Errors);
        }

        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }

        return await nextBehavior(cancellationToken);
    }
}
