using Microsoft.EntityFrameworkCore;
using NoTMS.Auth.Infrastructure.Data;
using NoTMS.Auth.Infrastructure.Sessions;
using Npgsql;
using Xunit;

namespace NoTMS.Login.IntegrationTests;

public sealed class ExpiredSessionCleanupTests
{
    [PostgresFact]
    public async Task DeletesOldestExpiredSessionsInBatchesAndSkipsLockedRows()
    {
        var schema = $"cleanup_{Guid.NewGuid():N}";
        var connection = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable("NOTMS_TEST_POSTGRES"))
        {
            SearchPath = schema,
            Pooling = false,
            CommandTimeout = 5
        };
        var options = new DbContextOptionsBuilder<AuthDbContext>().UseNpgsql(connection.ConnectionString).Options;
        await using var db = new AuthDbContext(options);
        await db.Database.OpenConnectionAsync();
        await using var ddl = db.Database.GetDbConnection().CreateCommand();
        ddl.CommandText = $"CREATE SCHEMA {schema}";
        await ddl.ExecuteNonQueryAsync();
        try
        {
            await db.Database.ExecuteSqlRawAsync(db.Database.GenerateCreateScript());
            db.Users.Add(new Microsoft.AspNetCore.Identity.IdentityUser { Id = "cleanup" });
            await db.SaveChangesAsync();
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO "RefreshSessions" ("SessionId", "TokenHash", "UserId", "ExpiresAt")
                SELECT gen_random_uuid(), i::text, 'cleanup', now() - i * interval '1 day'
                FROM generate_series(-1, 1001) i;
                INSERT INTO "UsedRefreshTokens" ("SessionId", "TokenHash")
                SELECT "SessionId", 'used-' || "TokenHash" FROM "RefreshSessions";
                """);

            await using var other = new AuthDbContext(options);
            await using var transaction = await other.Database.BeginTransactionAsync();
            await other.Database.ExecuteSqlRawAsync("""
                SELECT 1 FROM "RefreshSessions" WHERE "TokenHash" = '1001' FOR UPDATE
                """);

            Assert.Equal(1000, await ExpiredSessionCleanupService.DeleteBatchAsync(db, default));
            Assert.Equal(["-1", "0", "1001"], await db.RefreshSessions.OrderByDescending(s => s.ExpiresAt)
                .Select(s => s.TokenHash).ToArrayAsync());
            Assert.Equal(1, await ExpiredSessionCleanupService.DeleteBatchAsync(db, default));
            await transaction.RollbackAsync();
            Assert.Equal(1, await ExpiredSessionCleanupService.DeleteBatchAsync(db, default));
            Assert.Equal("used--1", await db.UsedRefreshTokens.Select(t => t.TokenHash).SingleAsync());
            Assert.Equal("-1", await db.RefreshSessions.Select(s => s.TokenHash).SingleAsync());
        }
        finally
        {
            ddl.CommandText = $"DROP SCHEMA {schema} CASCADE";
            await ddl.ExecuteNonQueryAsync();
        }
    }
}

internal sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("NOTMS_TEST_POSTGRES") is null)
        {
            Skip = "Requires NOTMS_TEST_POSTGRES.";
        }
    }
}
