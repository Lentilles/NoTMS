using Asp.Versioning;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NoTMS.Auth.Infrastructure.Extensions;
using NoTMS.WebApi.Extensions.Contracts;
using NoTMS.WebApi.Extensions.Extensions.DependencyInjection;
using NoTMS.Deploy.Development.ServiceDefaults;
using NoTMS.WebApi;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();


builder.Services.AddJwtConfiguration(builder.Configuration);
builder.Services.AddAuthorization();

builder.Services.AddOpenApi(options => options.AddScalarTransformers());
builder.Services.AddEndpoints(AssemblyReference.ApiAssemblies);
builder.Services.AddBaseApiVersioning(EndpointVersion.V1.Number);

builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddIdentityServices();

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

app.UseAuthentication();
app.UseAuthorization();
        
app.Run();