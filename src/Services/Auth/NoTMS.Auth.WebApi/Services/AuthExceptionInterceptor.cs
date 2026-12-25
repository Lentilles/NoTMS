using System;
using System.Data.Common;
using System.Threading.Tasks;
using FluentValidation;
using Grpc.Core;
using Grpc.Core.Interceptors;

namespace NoTMS.Auth.WebApi.Services;

internal sealed class AuthExceptionInterceptor : Interceptor
{
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request, ServerCallContext context, UnaryServerMethod<TRequest, TResponse> continuation)
    {
        try
        {
            return await continuation(request, context);
        }
        catch (ValidationException)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid request."));
        }
        catch (Exception exception) when (IsTransientDatabaseError(exception))
        {
            throw new RpcException(new Status(StatusCode.Unavailable, "Session store unavailable."));
        }
    }

    private static bool IsTransientDatabaseError(Exception? error)
    {
        while (error is not null)
        {
            if (error is DbException { IsTransient: true })
            {
                return true;
            }

            error = error.InnerException;
        }

        return false;
    }
}
