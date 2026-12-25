using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;
using NoTMS.Auth.Infrastructure.Extensions;
using NoTMS.Auth.WebApi;

var builder = WebApplication.CreateBuilder(args);
builder.AddAuthApi();
var app = builder.Build();
app.MapAuthApi();

await app.Services.InitializeAuthAsync(app.Environment.IsDevelopment());
await app.RunAsync();
