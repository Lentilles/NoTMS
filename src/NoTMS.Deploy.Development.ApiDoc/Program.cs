using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
var apiUrl = builder.Configuration["Api:BaseUrl"]?.TrimEnd('/')
             ?? throw new InvalidOperationException("Set Api:BaseUrl.");

var app = builder.Build();

app.MapScalarApiReference(options =>
{
    options.WithOpenApiRoutePattern($"{apiUrl}/openapi/{{documentName}}.json");
    options.AddServer(apiUrl, "NoTMS API");
});

app.Run();