using System.Threading.Tasks;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using NoTMS.Auth.Application.Login;
using NoTMS.Auth.Application.Register;
using NoTMS.Auth.Application.Sessions;
using NoTMS.Auth.Contracts.Grpc.V1;
using NoTMS.Libraries.Exceptions;
using NoTMS.Mediator.Abstraction.Dispatcher;

namespace NoTMS.Auth.WebApi.Services;

internal sealed class AuthGrpcService(ICommandDispatcher commands, IQueryDispatcher queries)
    : AuthService.AuthServiceBase
{
    public override async Task<Empty> Register(RegisterRequest request, ServerCallContext context)
    {
        var command = new RegisterCommand(request.FirstName, request.LastName, request.Email, request.Password);
        var result = await commands.SendAsync(command, context.CancellationToken);
        return result switch
        {
            UserRegistered or UserAlreadyExists => new Empty(),
            UserRegistrationFailed =>
                throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid registration.")),
            null => throw UninitializedUnionException.For<UserRegistrationResult>()
        };
    }

    public override async Task<Session> Login(LoginRequest request, ServerCallContext context)
    {
        var result = await commands.SendAsync(
            new LoginCommand(request.Email, request.Password), context.CancellationToken);

        return result switch
        {
            AuthSession session => ToResponse(session),
            InvalidCredentials or UserBlocked => throw Unauthenticated(),
            null => throw UninitializedUnionException.For<LoginResult>()
        };
    }

    public override async Task<ValidateTokenResponse> ValidateToken(ValidateTokenRequest request, ServerCallContext context)
    {
        var user = await queries.QueryAsync(new ValidateTokenQuery(request.AccessToken), context.CancellationToken)
            ?? throw Unauthenticated();

        return new ValidateTokenResponse
        {
            UserId = user.UserId,
            SessionId = user.SessionId.ToString("N"),
            Roles = { user.Roles }
        };
    }

    public override async Task<Session> Refresh(RefreshRequest request, ServerCallContext context)
    {
        var result = await commands.SendAsync(new RefreshCommand(request.RefreshToken), context.CancellationToken);
        return result switch
        {
            AuthSession session => ToResponse(session),
            InvalidRefreshToken or RefreshTokenExpired or RefreshTokenReused => throw Unauthenticated(),
            null => throw UninitializedUnionException.For<RefreshResult>()
        };
    }

    public override async Task<Empty> Logout(LogoutRequest request, ServerCallContext context)
    {
        await commands.SendAsync(new LogoutCommand(request.RefreshToken), context.CancellationToken);
        return new Empty();
    }

    private static Session ToResponse(AuthSession session)
        => new() { AccessToken = session.AccessToken, RefreshToken = session.RefreshToken };

    private static RpcException Unauthenticated()
        => new(new Status(StatusCode.Unauthenticated, "Invalid credentials."));
}
