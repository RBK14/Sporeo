// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;

/// <summary>
/// Migrates the PostgreSQL contexts registered in a service provider, typically from a migrator at startup. The
/// contexts are configured with <see cref="PostgresDbContextOptionsBuilderExtensions.UsePostgres"/>.
/// </summary>
public static class PostgresMigrationExtensions
{
    /// <summary>
    /// Resolves <typeparamref name="TContext"/> in a scope of its own, creates the database when it does not exist,
    /// then the migrations history table, and applies the pending migrations. Contexts that share a database call it
    /// one after another; only the first creates the database.
    /// </summary>
    /// <typeparam name="TContext">The context to migrate.</typeparam>
    /// <param name="serviceProvider">The root service provider.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when the migrations have been applied.</returns>
    public static async Task MigratePostgresAsync<TContext>(
        this IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);

        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TContext>();

        await MigratePostgresAsync(dbContext.Database, cancellationToken);
    }

    private static async Task MigratePostgresAsync(DatabaseFacade database, CancellationToken cancellationToken)
    {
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
