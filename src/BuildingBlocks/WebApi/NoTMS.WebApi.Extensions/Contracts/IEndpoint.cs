using Microsoft.AspNetCore.Routing;

namespace NoTMS.WebApi.Extensions.Contracts;

public interface IEndpoint
{
    void MapEndpoint(IEndpointRouteBuilder app);
}