using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace NoTMS.Auth.Infrastructure.Data;

internal sealed class AuthDbContext(DbContextOptions<AuthDbContext> options) : IdentityDbContext(options)
{
    public DbSet<RefreshSession> RefreshSessions => Set<RefreshSession>();
    public DbSet<UsedRefreshToken> UsedRefreshTokens => Set<UsedRefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<IdentityUser>().HasIndex(user => user.NormalizedEmail).IsUnique();

        var sessions = builder.Entity<RefreshSession>();
        sessions.HasKey(session => session.SessionId);
        sessions.Property(session => session.TokenHash).HasMaxLength(64);
        sessions.Property(session => session.AccessTokenHash).HasMaxLength(64);
        sessions.HasIndex(session => session.AccessTokenHash).IsUnique();
        sessions.HasIndex(session => session.TokenHash).IsUnique();
        sessions.HasOne<IdentityUser>().WithMany().HasForeignKey(session => session.UserId);

        sessions.HasIndex(session => session.ExpiresAt);

        var usedTokens = builder.Entity<UsedRefreshToken>();
        usedTokens.HasKey(token => token.TokenHash);
        usedTokens.Property(token => token.TokenHash).HasMaxLength(64);
        usedTokens.HasOne<RefreshSession>().WithMany().HasForeignKey(token => token.SessionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
