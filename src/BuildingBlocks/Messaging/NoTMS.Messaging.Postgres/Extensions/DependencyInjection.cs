using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.Postgresql;

namespace NoTMS.Messaging.Postgres.Extensions;

public static class DependencyInjection
{
    public static WolverineOptions UsePostgresPersistence(
        this WolverineOptions options,
        string connectionString)
    {
        options.PersistMessagesWithPostgresql(
            connectionString,
            "wolverine");

        options.UseEntityFrameworkCoreTransactions();

        return options;
    }
}
