using System;

namespace NoTMS.Auth.Infrastructure.Data;

internal sealed class UsedRefreshToken
{
    public required string TokenHash { get; init; }
    public required Guid SessionId { get; init; }
}
