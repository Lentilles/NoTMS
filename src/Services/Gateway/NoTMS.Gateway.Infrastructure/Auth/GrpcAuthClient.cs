using Grpc.Core;
using NoTMS.Auth.Contracts.Grpc.V1;
using NoTMS.Gateway.Application.Auth;
using NoTMS.Gateway.Application.Auth.Login;
using NoTMS.Gateway.Application.Auth.Refresh;

namespace NoTMS.Gateway.Infrastructure.Auth;

internal sealed class GrpcAuthClient(AuthService.AuthServiceClient client, AuthClientOptions options) : IAuthClient
{
    public async Task<LoginResult> LoginAsync(string email, string password, CancellationToken cancellationToken)
    {
        try
        {
            using var call = client.LoginAsync(new LoginRequest { Email = email, Password = password },
                CreateCall(cancellationToken));
            return ReadSession(await call.ResponseAsync);
        }
        catch (RpcException exception)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return exception.StatusCode switch
            {
                StatusCode.InvalidArgument => new InvalidAuthRequest(),
                StatusCode.Unauthenticated => new InvalidCredentials(),
                StatusCode.PermissionDenied => new AccessDenied(),
                StatusCode.NotFound => new AuthResourceNotFound(),
                _ => throw new AuthServiceException(exception.StatusCode, exception)
            };
        }
    }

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

    public async Task<RefreshResult> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        try
        {
            using var call = client.RefreshAsync(new RefreshRequest { RefreshToken = refreshToken },
                CreateCall(cancellationToken));
            return ReadSession(await call.ResponseAsync);
        }
        catch (RpcException exception)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return exception.StatusCode switch
            {
                StatusCode.InvalidArgument => new InvalidAuthRequest(),
                StatusCode.Unauthenticated => new InvalidRefreshToken(),
                StatusCode.PermissionDenied => new AccessDenied(),
                StatusCode.NotFound => new AuthResourceNotFound(),
                _ => throw new AuthServiceException(exception.StatusCode, exception)
            };
        }
    }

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

    private static AuthSession ReadSession(Session session)
    {
        if (!OpaqueTokenFormat.IsValid(session.AccessToken) ||
            !OpaqueTokenFormat.IsValid(session.RefreshToken) ||
            session.AccessToken == session.RefreshToken)
        {
            throw new InvalidAuthSessionException();
        }

        return new AuthSession(AccessToken: session.AccessToken, RefreshToken: session.RefreshToken);
    }
}
