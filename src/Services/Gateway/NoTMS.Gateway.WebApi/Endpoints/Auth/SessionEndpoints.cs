using System.Security.Claims;
using JetBrains.Annotations;
using NoTMS.Gateway.Application.Auth;
using NoTMS.Gateway.Application.Auth.Logout;
using NoTMS.Gateway.Application.Auth.Refresh;
using NoTMS.Libraries.Exceptions;
using NoTMS.Mediator.Abstraction.Dispatcher;
using NoTMS.WebApi.Extensions.Contracts;

namespace NoTMS.Gateway.WebApi.Endpoints.Auth;

[UsedImplicitly]
internal sealed class SessionEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/auth").WithTags("Auth")
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .ProducesProblem(StatusCodes.Status504GatewayTimeout);
        auth.MapGet("/me", GetCurrentUser).RequireAuthorization()
            .WithName("CurrentUser").Produces(StatusCodes.Status401Unauthorized);
        auth.MapPost("/refresh", RefreshAsync).AllowAnonymous()
            .WithName("Refresh")
            .Produces<AuthSession>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        auth.MapPost("/logout", LogoutAsync).AllowAnonymous()
            .WithName("Logout")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }

    private static AuthenticatedUser GetCurrentUser(ClaimsPrincipal user, HttpResponse response)
    {
        response.Headers.CacheControl = "no-store";
        return new AuthenticatedUser(user.FindFirstValue(ClaimTypes.NameIdentifier)!,
            user.FindFirstValue(ClaimTypes.Sid)!, user.FindAll(ClaimTypes.Role).Select(role => role.Value).ToArray());
    }

    private static async Task<IResult> RefreshAsync(
        RefreshCommand request, ICommandDispatcher dispatcher, HttpResponse response, CancellationToken cancellationToken)
    {
        response.Headers.CacheControl = "no-store";
        if (!OpaqueTokenFormat.IsValid(request.RefreshToken))
        {
            return Results.Problem(statusCode: StatusCodes.Status422UnprocessableEntity);
        }

        var result = await dispatcher.SendAsync(request, cancellationToken);
        return result switch
        {
            AuthSession session => TypedResults.Ok(session),
            InvalidRefreshToken => Results.Problem(statusCode: StatusCodes.Status400BadRequest),
            InvalidAuthRequest => Results.Problem(statusCode: StatusCodes.Status422UnprocessableEntity),
            AccessDenied => Results.Problem(statusCode: StatusCodes.Status403Forbidden),
            AuthResourceNotFound => Results.Problem(statusCode: StatusCodes.Status404NotFound),
            null => throw UninitializedUnionException.For<RefreshResult>()
        };
    }

    private static async Task<IResult> LogoutAsync(
        LogoutCommand request, ICommandDispatcher dispatcher, CancellationToken cancellationToken)
    {
        if (!OpaqueTokenFormat.IsValid(request.RefreshToken))
        {
            return Results.Problem(statusCode: StatusCodes.Status422UnprocessableEntity);
        }

        await dispatcher.SendAsync(request, cancellationToken);
        return TypedResults.NoContent();
    }
}
