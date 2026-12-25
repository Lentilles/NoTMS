using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using NoTMS.Auth.Validation.Login;
using NoTMS.Auth.Validation.Register;
using NoTMS.Deploy.Development.ServiceDefaults;
using NoTMS.Gateway.Application;
using NoTMS.Gateway.Application.Auth;
using NoTMS.Gateway.Application.Auth.Login;
using NoTMS.Gateway.Infrastructure;
using NoTMS.Gateway.WebApi.Authentication;
using NoTMS.Mediator.FluentValidation.Extensions;
using NoTMS.Mediator.Scrutor.Extensions;
using NoTMS.WebApi.Extensions.Contracts;
using NoTMS.WebApi.Extensions.Extensions.DependencyInjection;

namespace NoTMS.Gateway.WebApi;

public static class GatewayApi
{
    public static WebApplication Build(WebApplicationBuilder builder)
    {
        builder.AddServiceDefaults(enableHttpResilience: false);
        var services = builder.Services;
        services.AddOpenApi(BearerOpenApi.Configure);
        services.AddBaseApiVersioning(EndpointVersion.V1.Number);
        services.AddEndpoints(typeof(GatewayApi).Assembly);
        services.AddProblemDetails();
        services.AddAuthRateLimiting(builder.Configuration);
        services.AddExceptionHandler<GatewayExceptionHandler>();

        services.AddCqrs(GatewayApplicationReference.Assembly);
        services.AddCqrsFluentValidation(GatewayApplicationReference.Assembly);
        services.AddScoped<IValidator<LoginCommand>, LoginValidator<LoginCommand>>();
        services.AddScoped<IValidator<RegistrationRequest>, RegisterValidator<RegistrationRequest>>();

        var auth = builder.Configuration.GetRequiredSection("Auth");
        var address = new Uri(auth.GetRequiredSection("Address").Value!);
        if (address.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException("Auth:Address must use HTTPS.");
        }

        services.AddAuthClient(address, auth.GetValue<TimeSpan>("Timeout"), auth["TrustedRootPem"]);
        services.AddAuthentication(GrpcAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, GrpcAuthenticationHandler>(
                GrpcAuthenticationHandler.SchemeName, _ => { });
        services.AddAuthorization(options => options.FallbackPolicy = options.DefaultPolicy);

        var app = builder.Build();
        app.UseExceptionHandler();
        app.UseHttpsRedirection();
        app.UseRouting();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi().AllowAnonymous().DisableRateLimiting();
        }

        var versions = app.NewApiVersionSet().HasApiVersion(EndpointVersion.V1.ApiVersion)
            .ReportApiVersions().Build();
        app.MapEndpoints(app.MapVersionedGroup(versions));
        app.MapDefaultEndpoints();
        return app;
    }
}
