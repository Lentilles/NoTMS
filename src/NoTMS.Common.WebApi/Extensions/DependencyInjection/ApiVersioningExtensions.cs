using Asp.Versioning;
using Asp.Versioning.Builder;

namespace NoTMS.WebApi.Extensions.DependencyInjection;

internal static class ApiVersioningExtensions
{
    internal static void AddBaseApiVersioning(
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
    
    internal static IEndpointRouteBuilder MapVersionedGroup(
        this IEndpointRouteBuilder app,
        ApiVersionSet versionSet)
    {
        return app.MapGroup("v{apiVersion:apiVersion}").WithApiVersionSet(versionSet);
    }
}
