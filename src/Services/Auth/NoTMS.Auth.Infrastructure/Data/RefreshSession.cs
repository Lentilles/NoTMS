using System;

namespace NoTMS.Auth.Infrastructure.Data;

internal sealed class RefreshSession
{
    public required string TokenHash { get; init; }
    public required Guid SessionId { get; init; }
    public string? AccessTokenHash { get; init; }
    public DateTimeOffset? AccessExpiresAt { get; init; }
    public string? SecurityStamp { get; init; }
    public required string UserId { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
}
