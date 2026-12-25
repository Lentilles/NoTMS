using System;
using Microsoft.Extensions.Configuration;

namespace NoTMS.Auth.Infrastructure.Sessions;

internal sealed class SessionSettings
{
    public TimeSpan AccessLifetime { get; }
    public TimeSpan RefreshLifetime { get; }

    public SessionSettings(IConfiguration configuration)
    {
        var settings = configuration.GetRequiredSection("Sessions");
        AccessLifetime = settings.GetValue<TimeSpan>("AccessLifetime");
        RefreshLifetime = settings.GetValue<TimeSpan>("RefreshLifetime");
        if (AccessLifetime < TimeSpan.FromSeconds(1) || RefreshLifetime <= AccessLifetime)
        {
            throw new InvalidOperationException("Sessions requires 1s <= AccessLifetime < RefreshLifetime.");
        }
    }
}
