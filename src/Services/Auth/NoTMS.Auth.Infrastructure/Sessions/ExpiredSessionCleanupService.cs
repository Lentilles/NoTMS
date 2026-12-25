using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NoTMS.Auth.Infrastructure.Data;

namespace NoTMS.Auth.Infrastructure.Sessions;

internal sealed partial class ExpiredSessionCleanupService(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<ExpiredSessionCleanupService> logger) : BackgroundService
{
    private const int BatchSize = 1000;
    private static readonly TimeSpan s_interval = TimeSpan.FromMinutes(5);

    private static readonly string s_sql = $"""
        WITH expired AS (
            SELECT "TokenHash"
            FROM "RefreshSessions"
            WHERE "ExpiresAt" <= now()
            ORDER BY "ExpiresAt"
            LIMIT {BatchSize} FOR UPDATE SKIP LOCKED
        ), deleted AS (
            DELETE FROM "RefreshSessions" AS session
            USING expired
            WHERE session."TokenHash" = expired."TokenHash"
            RETURNING 1
        )
        SELECT count(*)::int AS "Value" FROM deleted
        """;

    private static readonly Func<AuthDbContext, IAsyncEnumerable<int>> s_deleteBatch =
        EF.CompileAsyncQuery((AuthDbContext db) => db.Database.SqlQueryRaw<int>(s_sql));

    internal static ValueTask<int> DeleteBatchAsync(AuthDbContext db, CancellationToken cancellationToken) =>
        s_deleteBatch(db).SingleAsync(cancellationToken);

    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to clean up expired refresh sessions.")]
    private partial void LogCleanupFailed(Exception exception);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
                if (!db.Database.IsNpgsql())
                {
                    return;
                }

                while (await DeleteBatchAsync(db, stoppingToken) == BatchSize)
                {
                    stoppingToken.ThrowIfCancellationRequested();
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                LogCleanupFailed(exception);
            }

            await Task.Delay(s_interval, timeProvider, stoppingToken);
        }
    }
}
