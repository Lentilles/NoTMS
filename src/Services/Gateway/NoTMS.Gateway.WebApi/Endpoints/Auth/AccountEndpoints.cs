using JetBrains.Annotations;
using NoTMS.Gateway.Application.Auth;
using NoTMS.Gateway.Application.Auth.Login;
using NoTMS.Gateway.WebApi.Authentication;
using NoTMS.Libraries.Exceptions;
using NoTMS.Mediator.Abstraction.Dispatcher;
using NoTMS.WebApi.Extensions.Contracts;

namespace NoTMS.Gateway.WebApi.Endpoints.Auth;

[UsedImplicitly]
internal sealed class AccountEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/auth").WithTags("Auth")
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .ProducesProblem(StatusCodes.Status504GatewayTimeout);
        auth.MapPost("/login", LoginAsync)
            .AllowAnonymous()
            .RequireRateLimiting(AuthRateLimiting.Login)
            .WithName("Login")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .Produces<AuthSession>()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        auth.MapPost("/register", RegisterAsync)
            .AllowAnonymous()
            .RequireRateLimiting(AuthRateLimiting.Register)
            .WithName("Register")
            .Produces(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }

    private static async Task<IResult> RegisterAsync(
        RegistrationRequest request, ICommandDispatcher dispatcher, HttpResponse response, CancellationToken cancellationToken)
    {
        response.Headers.CacheControl = "no-store";
        bool accepted = await dispatcher.SendAsync(request, cancellationToken);
        return accepted
            ? Results.Accepted()
            : Results.Problem(statusCode: StatusCodes.Status422UnprocessableEntity);
    }

    private static async Task<IResult> LoginAsync(
        LoginCommand command, ICommandDispatcher dispatcher, HttpResponse response, CancellationToken cancellationToken)
    {
        response.Headers.CacheControl = "no-store";
        var result = await dispatcher.SendAsync(command, cancellationToken);
        if (result is InvalidCredentials)
        {
            response.Headers.WWWAuthenticate = "NoTMS-Login realm=\"NoTMS\"";
        }

        return result switch
        {
            AuthSession session => TypedResults.Ok(session),
            InvalidCredentials => Results.Problem(statusCode: StatusCodes.Status401Unauthorized),
            InvalidAuthRequest => Results.Problem(statusCode: StatusCodes.Status422UnprocessableEntity),
            AccessDenied => Results.Problem(statusCode: StatusCodes.Status403Forbidden),
            AuthResourceNotFound => Results.Problem(statusCode: StatusCodes.Status404NotFound),
            null => throw UninitializedUnionException.For<LoginResult>()
        };
    }
}
