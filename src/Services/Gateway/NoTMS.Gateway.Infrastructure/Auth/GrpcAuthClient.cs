using Grpc.Core;
using NoTMS.Auth.Contracts.Grpc.V1;
using NoTMS.Gateway.Application.Auth;
using Result;

namespace NoTMS.Gateway.Infrastructure.Auth;

internal sealed class GrpcAuthClient(AuthService.AuthServiceClient client, AuthClientOptions options) : IAuthClient
{
    public Task<Result<AuthSession>> LoginAsync(string email, string password, CancellationToken cancellationToken)
        => GetSessionAsync(call => client.LoginAsync(new LoginRequest
        {
            Email = email,
            Password = password
        }, call), cancellationToken);

    public async Task<bool> RegisterAsync(RegistrationRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await client.RegisterAsync(new RegisterRequest
            {
                FirstName = request.FirstName,
                LastName = request.LastName,
                Email = request.Email,
                Password = request.Password
            }, CreateCall(cancellationToken));
            return true;
        }
        catch (RpcException exception)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return exception.StatusCode switch
            {
                StatusCode.InvalidArgument => false,
                StatusCode.AlreadyExists => true, // Compatibility with older Auth instances.
                _ => throw new AuthServiceException(exception.StatusCode, exception)
            };
        }
    }

    public Task<Result<AuthSession>> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
        => GetSessionAsync(call => client.RefreshAsync(new RefreshRequest { RefreshToken = refreshToken }, call),
            cancellationToken);

    public async Task<AuthenticatedUser?> ValidateTokenAsync(string accessToken, CancellationToken cancellationToken)
    {
        try
        {
            var response = await client.ValidateTokenAsync(
                new ValidateTokenRequest { AccessToken = accessToken }, CreateCall(cancellationToken));
            if (string.IsNullOrWhiteSpace(response.UserId) || string.IsNullOrWhiteSpace(response.SessionId))
            {
                throw new InvalidAuthSessionException();
            }

            return new AuthenticatedUser(response.UserId, response.SessionId, response.Roles.ToArray());
        }
        catch (RpcException exception)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (exception.StatusCode == StatusCode.Unauthenticated)
            {
                return null;
            }

            throw new AuthServiceException(exception.StatusCode, exception);
        }
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken cancellationToken)
    {
        try
        {
            await client.LogoutAsync(new LogoutRequest { RefreshToken = refreshToken }, CreateCall(cancellationToken));
        }
        catch (RpcException exception)
        {
            cancellationToken.ThrowIfCancellationRequested();
            throw new AuthServiceException(exception.StatusCode, exception);
        }
    }

    private CallOptions CreateCall(CancellationToken cancellationToken)
        => new(deadline: DateTime.UtcNow.Add(options.Timeout), cancellationToken: cancellationToken);

    private async Task<Result<AuthSession>> GetSessionAsync(
        Func<CallOptions, AsyncUnaryCall<Session>> send, CancellationToken cancellationToken)
    {
        try
        {
            using var call = send(CreateCall(cancellationToken));
            var session = await call.ResponseAsync;
            if (!OpaqueTokenFormat.IsValid(session.AccessToken) ||
                !OpaqueTokenFormat.IsValid(session.RefreshToken) ||
                session.AccessToken == session.RefreshToken)
            {
                throw new InvalidAuthSessionException();
            }

            return new AuthSession(AccessToken: session.AccessToken, RefreshToken: session.RefreshToken);
        }
        catch (RpcException exception)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return exception.StatusCode switch
            {
                StatusCode.InvalidArgument => new ValidationError("InvalidRequest"),
                StatusCode.Unauthenticated => new UnauthorizedError("InvalidCredentials"),
                StatusCode.PermissionDenied => new ForbiddenError("AccessDenied"),
                StatusCode.NotFound => new NotFoundError("NotFound"),
                _ => throw new AuthServiceException(exception.StatusCode, exception)
            };
        }
    }
}
