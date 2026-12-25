using Microsoft.Extensions.Logging;
using NoTMS.Mediator.Abstraction.Pipeline;
using NoTMS.Mediator.Abstraction.Requests;

namespace NoTMS.Mediator.Scrutor.Behaviors;

public sealed partial class LoggingBehavior<TRequest, TResult>(ILogger<LoggingBehavior<TRequest, TResult>> logger)
    : IPipelineBehavior<TRequest, TResult> where TRequest : IRequest<TResult>
{
    public async Task<TResult> HandleAsync(TRequest request, RequestHandlerDelegate<TResult> nextBehavior, CancellationToken cancellationToken)
    {
        if (!logger.IsEnabled(LogLevel.Debug))
        {
            return await nextBehavior(cancellationToken);
        }

        string? requestType = typeof(TRequest).FullName;
        LogRequestStarted(requestType);
        try
        {
            var result = await nextBehavior(cancellationToken);
            LogRequestCompleted(requestType);
            return result;
        }
        catch (Exception exception)
        {
            LogRequestFailed(requestType, exception);
            throw;
        }
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Debug, SkipEnabledCheck = true, Message = "Handling request {RequestType}")]
    private partial void LogRequestStarted(string? requestType);

    [LoggerMessage(EventId = 2, Level = LogLevel.Debug, SkipEnabledCheck = true, Message = "Handled request {RequestType}")]
    private partial void LogRequestCompleted(string? requestType);

    [LoggerMessage(EventId = 3, Level = LogLevel.Debug, SkipEnabledCheck = true, Message = "Request {RequestType} failed")]
    private partial void LogRequestFailed(string? requestType, Exception exception);
}
