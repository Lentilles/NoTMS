using Microsoft.Extensions.Diagnostics.HealthChecks;
using NoTMS.WebApi.Contracts;

namespace NoTMS.WebApi.Endpoints;

public class Health : IEndpoint
{
    internal const string Endpoint = "/health";

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(Endpoint, async (HealthCheckService checks, CancellationToken ct) =>
            {
                var report = await checks.CheckHealthAsync(ct);
                return report.Status == HealthStatus.Unhealthy
                    ? Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Service unhealthy")
                    : Results.Ok();
            })
            .AllowAnonymous()
            .MapToApiVersion(EndpointVersion.V1.ApiVersion)
            .WithTags("Service")
            .WithName("Health")
            .WithDescription("Checks is services is healthy")
            .Produces(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
    }
}