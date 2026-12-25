using NoTMS.Gateway.WebApi;

var app = GatewayApi.Build(WebApplication.CreateBuilder(args));
await app.RunAsync();
