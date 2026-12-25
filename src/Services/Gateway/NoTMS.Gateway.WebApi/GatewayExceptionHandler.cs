using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using NoTMS.Gateway.Infrastructure.Auth;

namespace NoTMS.Gateway.WebApi;

internal sealed class GatewayExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        int status = exception switch
        {
            ValidationException => StatusCodes.Status422UnprocessableEntity,
            AuthServiceException { IsTimeout: true } => StatusCodes.Status504GatewayTimeout,
            AuthServiceException { IsUnavailable: true } => StatusCodes.Status503ServiceUnavailable,
            AuthServiceException or InvalidAuthSessionException => StatusCodes.Status502BadGateway,
            _ => 0
        };

        if (status == 0)
        {
            return false;
        }

        await Results.Problem(statusCode: status).ExecuteAsync(context);
        return true;
    }
}
