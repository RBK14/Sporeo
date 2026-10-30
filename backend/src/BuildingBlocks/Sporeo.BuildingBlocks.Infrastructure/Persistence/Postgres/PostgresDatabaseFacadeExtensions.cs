using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage;

namespace Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;

/// <summary>
/// Applies the migrations of a context configured with
/// <see cref="PostgresDbContextOptionsBuilderExtensions.UsePostgres"/>.
/// </summary>
public static class PostgresDatabaseFacadeExtensions
{
    /// <summary>
    /// Creates the database when it does not exist, then the migrations history table, and applies the pending
    /// migrations. Contexts that share a database call it one after another; only the first creates the database.
    /// </summary>
    /// <param name="database">The database of the context to migrate.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when the migrations have been applied.</returns>
    public static async Task MigratePostgresAsync(
        this DatabaseFacade database,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(database);

        // On an empty PostgreSQL database EF Core reads the migrations history before it creates the table, and logs
        // the failed read as an error although it recovers. Creating the database and the table first keeps that log
        // clean; the migrations themselves still run under the EF Core migration lock. The table script also creates
        // the schema of a history table kept outside public, so a context with its own schema needs nothing more.
        var databaseCreator = database.GetService<IRelationalDatabaseCreator>();
        if (!await databaseCreator.ExistsAsync(cancellationToken))
            await databaseCreator.CreateAsync(cancellationToken);

        await database.GetService<IHistoryRepository>().CreateIfNotExistsAsync(cancellationToken);
        await database.MigrateAsync(cancellationToken);
    }
}
