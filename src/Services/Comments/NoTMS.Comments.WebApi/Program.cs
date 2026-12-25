using Asp.Versioning;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NoTMS.Comments.WebApi;
using NoTMS.WebApi.Extensions.Contracts;
using NoTMS.WebApi.Extensions.Extensions.DependencyInjection;
using NoTMS.Deploy.Development.ServiceDefaults;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddAuthorization();

builder.Services.AddOpenApi(options => options.AddScalarTransformers());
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
