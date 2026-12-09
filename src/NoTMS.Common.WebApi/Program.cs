using Asp.Versioning;
using NoTMS.WebApi.Contracts;
using NoTMS.WebApi.Extensions.DependencyInjection;

namespace NoTMS.WebApi;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddAuthorization();

        builder.Services.AddOpenApi();
        builder.Services.AddHealthChecks();
        builder.Services.AddEndpoints(AssemblyReference.ApiAssemblies);
        builder.Services.AddBaseApiVersioning(EndpointVersion.V1.Number);

        var app = builder.Build();
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }
        
        var versionSet = app.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(EndpointVersion.V1.Number))
            .ReportApiVersions()
            .Build();

        app.MapEndpoints(app.MapVersionedGroup(versionSet));

        app.UseHttpsRedirection();
        app.UseAuthorization();
        
        app.Run();
    }
}
