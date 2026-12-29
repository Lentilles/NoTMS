namespace NoTMS.Auth.Application.Sessions;

public sealed record VerifiedUser(string UserId, string SecurityStamp)
{
    public override string ToString() => nameof(VerifiedUser);
}

public sealed record AuthenticatedUser(string UserId, Guid SessionId, string[] Roles);

public interface ISessionStore
{
    Task<AuthSession> IssueAsync(VerifiedUser user, CancellationToken cancellationToken);
    Task<AuthenticatedUser?> ValidateAsync(string accessToken, CancellationToken cancellationToken);
    Task<RefreshResult> RefreshAsync(string refreshToken, CancellationToken cancellationToken);
    Task<bool> RevokeAsync(string refreshToken, CancellationToken cancellationToken);
}
