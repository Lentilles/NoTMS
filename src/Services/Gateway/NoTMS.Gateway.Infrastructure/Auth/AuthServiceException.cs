using Grpc.Core;

namespace NoTMS.Gateway.Infrastructure.Auth;

public sealed class AuthServiceException(StatusCode status, Exception innerException)
    : Exception("Auth service request failed.", innerException)
{
    public bool IsUnavailable => status == StatusCode.Unavailable;
    public bool IsTimeout => status == StatusCode.DeadlineExceeded;
}
