using System;
using System.Buffers.Text;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using NoTMS.Auth.Application.Sessions;
using NoTMS.Auth.Infrastructure.Data;

namespace NoTMS.Auth.Infrastructure.Sessions;

internal sealed class OpaqueSessionStore(
    AuthDbContext db, SessionSettings settings, TimeProvider clock) : ISessionStore
{
    private const int TokenLength = 43;

    private static string NewToken() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public async Task<AuthSession> IssueAsync(VerifiedUser user, CancellationToken cancellationToken)
    {
        var session = new AuthSession(NewToken(), NewToken());
        db.RefreshSessions.Add(new RefreshSession
        {
            SessionId = Guid.NewGuid(),
            TokenHash = Hash(session.RefreshToken),
            AccessTokenHash = Hash(session.AccessToken),
            AccessExpiresAt = clock.GetUtcNow() + settings.AccessLifetime,
            UserId = user.UserId,
            SecurityStamp = user.SecurityStamp,
            ExpiresAt = clock.GetUtcNow() + settings.RefreshLifetime
        });

        await db.SaveChangesAsync(cancellationToken);
        return session;
    }

    public async Task<AuthenticatedUser?> ValidateAsync(string accessToken, CancellationToken cancellationToken)
    {
        if (accessToken.Length != TokenLength)
        {
            return null;
        }

        string hash = Hash(accessToken);
        var active = await FindSessionAsync(db.RefreshSessions.Where(s => s.AccessTokenHash == hash), cancellationToken);
        var now = clock.GetUtcNow();
        if (active is null || active.Session.ExpiresAt <= now ||
            active.Session.AccessExpiresAt is not { } expiresAt || expiresAt <= now)
        {
            return null;
        }

        return new AuthenticatedUser(active.Session.UserId, active.Session.SessionId, active.Roles);
    }

    private sealed record SessionWithRoles(RefreshSession Session, string[] Roles);

    private async Task<SessionWithRoles?> FindSessionAsync(
        IQueryable<RefreshSession> sessions, CancellationToken cancellationToken)
    {
        var current = await (from session in sessions.AsNoTracking()
                             join user in db.Users on session.UserId equals user.Id
                             where session.SecurityStamp != null && session.SecurityStamp == user.SecurityStamp
                                 && !user.TwoFactorEnabled
                             select new
                             {
                                 Session = session,
                                 user.LockoutEnabled,
                                 user.LockoutEnd,
                                 Roles = (from membership in db.UserRoles
                                          join role in db.Roles on membership.RoleId equals role.Id
                                          where membership.UserId == user.Id && role.Name != null
                                          select role.Name!).ToArray()
                             }).SingleOrDefaultAsync(cancellationToken);

        if (current is null || current.LockoutEnabled && current.LockoutEnd > clock.GetUtcNow())
        {
            return null;
        }

        return new SessionWithRoles(current.Session, current.Roles);
    }

    public async Task<RefreshResult> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        if (refreshToken.Length != TokenLength)
        {
            return new InvalidRefreshToken();
        }

        string hash = Hash(refreshToken);
        var active = await FindSessionAsync(db.RefreshSessions.Where(s => s.TokenHash == hash), cancellationToken);
        if (active is null)
        {
            return await RevokeByUsedTokenAsync(hash, cancellationToken)
                ? new RefreshTokenReused()
                : new InvalidRefreshToken();
        }

        if (active.Session.ExpiresAt <= clock.GetUtcNow())
        {
            return new RefreshTokenExpired();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var pair = new AuthSession(NewToken(), NewToken());
        var now = clock.GetUtcNow();

        int updated = await db.RefreshSessions
            .Where(s => s.SessionId == active.Session.SessionId && s.TokenHash == hash)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(s => s.TokenHash, Hash(pair.RefreshToken))
                .SetProperty(s => s.AccessTokenHash, Hash(pair.AccessToken))
                .SetProperty(s => s.AccessExpiresAt, now + settings.AccessLifetime), cancellationToken);

        if (updated != 1)
        {
            return await RevokeByUsedTokenAsync(hash, cancellationToken)
                ? new RefreshTokenReused()
                : new InvalidRefreshToken();
        }

        db.UsedRefreshTokens.Add(new UsedRefreshToken
        {
            SessionId = active.Session.SessionId,
            TokenHash = hash
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return pair;

    }

    public async Task<bool> RevokeAsync(string refreshToken, CancellationToken cancellationToken)
    {
        if (refreshToken.Length != TokenLength)
        {
            return false;
        }

        string hash = Hash(refreshToken);
        int deleted = await db.RefreshSessions.Where(s => s.TokenHash == hash)
            .ExecuteDeleteAsync(cancellationToken);
        return deleted != 0 || await RevokeByUsedTokenAsync(hash, cancellationToken);
    }

    private async Task<bool> RevokeByUsedTokenAsync(string hash, CancellationToken cancellationToken)
    {
        int deleted = await db.RefreshSessions
            .Where(s => db.UsedRefreshTokens.Any(t => t.TokenHash == hash && t.SessionId == s.SessionId))
            .ExecuteDeleteAsync(cancellationToken);
        return deleted != 0;
    }
}
