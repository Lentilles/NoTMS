using System.Diagnostics;
using Microsoft.Extensions.Logging;
using NoTMS.Mediator.Abstraction.Pipeline;
using NoTMS.Mediator.Abstraction.Requests;

namespace NoTMS.Mediator.Scrutor.Behaviors;

public sealed partial class PerformanceBehavior<TRequest, TResult>(ILogger<PerformanceBehavior<TRequest, TResult>> logger)
    : IPipelineBehavior<TRequest, TResult> where TRequest : IRequest<TResult>
{
    public async Task<TResult> HandleAsync(TRequest request, RequestHandlerDelegate<TResult> nextBehavior, CancellationToken cancellationToken)
    {
        if (!logger.IsEnabled(LogLevel.Debug))
        {
            return await nextBehavior(cancellationToken);
        }

        long started = Stopwatch.GetTimestamp();
        try
        {
            return await nextBehavior(cancellationToken);
        }
        finally
        {
            var elapsed = Stopwatch.GetElapsedTime(started);
            LogRequestDuration(typeof(TRequest).FullName, elapsed.TotalMilliseconds);
        }
    }

    [LoggerMessage(EventId = 0, Level = LogLevel.Debug, SkipEnabledCheck = true,
        Message = "Request {RequestType} took {ElapsedMilliseconds} ms")]
    private partial void LogRequestDuration(string? requestType, double elapsedMilliseconds);
}
