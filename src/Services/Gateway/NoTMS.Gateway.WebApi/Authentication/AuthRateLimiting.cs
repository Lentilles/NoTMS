using System.Globalization;
using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace NoTMS.Gateway.WebApi.Authentication;

internal static class AuthRateLimiting
{
    internal const string Login = "login";
    internal const string Register = "register";

    internal static void AddAuthRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var limits = configuration.GetSection("RateLimiting");
        int total = limits.GetValue("RequestsPerMinute", 120);
        int login = limits.GetValue("LoginsPerMinute", 10);
        int register = limits.GetValue("RegistrationsPerMinute", 5);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(total);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(login);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(register);

        services.AddRateLimiter(options =>
        {
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, IPAddress>(
                context => PerAddress(context, total));
            options.AddPolicy(Login, context => PerAddress(context, login));
            options.AddPolicy(Register, context => PerAddress(context, register));
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = RejectAsync;
        });
    }

    private static RateLimitPartition<IPAddress> PerAddress(HttpContext context, int limit)
    {
        var address = context.Connection.RemoteIpAddress ?? IPAddress.None;
        return RateLimitPartition.GetFixedWindowLimiter(address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = limit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
    }

    private static async ValueTask RejectAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var headers = context.HttpContext.Response.Headers;
        headers.CacheControl = "no-store";
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            headers.RetryAfter = Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        }

        await Results.Problem(statusCode: StatusCodes.Status429TooManyRequests).ExecuteAsync(context.HttpContext);
    }
}
