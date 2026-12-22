using Asp.Versioning;
using Asp.Versioning.Builder;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace NoTMS.WebApi.Extensions.Extensions.DependencyInjection;

public static class ApiVersioningExtensions
{
    public static void AddBaseApiVersioning(
        this IServiceCollection services,
        int baseApiVersion)
    {
        services.AddApiVersioning(options =>
        {
            options.DefaultApiVersion = new ApiVersion(baseApiVersion);
            options.AssumeDefaultVersionWhenUnspecified = true;
            options.ReportApiVersions = true;
            options.ApiVersionReader = new UrlSegmentApiVersionReader();
        }).AddApiExplorer(options =>
        {
            options.GroupNameFormat = "'v'V";
            options.SubstituteApiVersionInUrl = true;
        });
    }
    
    public static IEndpointRouteBuilder MapVersionedGroup(
        this IEndpointRouteBuilder app,
        ApiVersionSet versionSet)
    {
        return app.MapGroup("v{apiVersion:apiVersion}").WithApiVersionSet(versionSet);
    }
}
