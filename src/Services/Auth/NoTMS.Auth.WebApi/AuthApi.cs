using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using NoTMS.Auth.Application.Login;
using NoTMS.Auth.Application.Register;
using NoTMS.Auth.Infrastructure.Extensions;
using NoTMS.Auth.Validation.Login;
using NoTMS.Auth.Validation.Register;
using NoTMS.Auth.WebApi.Services;
using NoTMS.Deploy.Development.ServiceDefaults;
using NoTMS.Mediator.FluentValidation.Extensions;
using NoTMS.Mediator.Scrutor.Extensions;

namespace NoTMS.Auth.WebApi;

public static class AuthApi
{
    public static void AddAuthApi(this WebApplicationBuilder builder)
    {
        builder.AddServiceDefaults();
        builder.Services.AddGrpc(options => options.Interceptors.Add<AuthExceptionInterceptor>());
        var application = typeof(LoginCommand).Assembly;
        builder.Services.AddCqrs(application);
        builder.Services.AddCqrsFluentValidation(application);
        builder.Services.AddScoped<IValidator<LoginCommand>, LoginValidator<LoginCommand>>();
        builder.Services.AddScoped<IValidator<RegisterCommand>, RegisterValidator<RegisterCommand>>();
        builder.Services.AddAuthInfrastructure(builder.Configuration);
        builder.Services.AddMessaging(builder.Configuration);
    }

    public static void MapAuthApi(this WebApplication app) => app.MapGrpcService<AuthGrpcService>();
}
