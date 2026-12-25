using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.DependencyInjection;
using NoTMS.Auth.Contracts.Grpc.V1;
using NoTMS.Gateway.Application.Auth;
using NoTMS.Gateway.Infrastructure.Auth;

namespace NoTMS.Gateway.Infrastructure;

internal sealed record AuthClientOptions(TimeSpan Timeout);

public static class DependencyInjection
{
    public static IServiceCollection AddAuthClient(
        this IServiceCollection services, Uri address, TimeSpan timeout, string? trustedRootPem = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeout, TimeSpan.Zero);

        services.AddSingleton(new AuthClientOptions(timeout));
        var client = services.AddGrpcClient<AuthService.AuthServiceClient>(options => options.Address = address);
        if (!string.IsNullOrWhiteSpace(trustedRootPem))
        {
            var root = X509Certificate2.CreateFromPem(trustedRootPem);
            client.UseSocketsHttpHandler((handler, _) =>
            {
                handler.SslOptions.CertificateChainPolicy = new X509ChainPolicy
                {
                    TrustMode = X509ChainTrustMode.CustomRootTrust,
                    CustomTrustStore = { root }
                };
            });
        }
        services.AddScoped<IAuthClient, GrpcAuthClient>();
        return services;
    }
}
