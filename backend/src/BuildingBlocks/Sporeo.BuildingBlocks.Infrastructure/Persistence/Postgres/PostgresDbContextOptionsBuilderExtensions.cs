// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;

namespace Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;

/// <summary>
/// The standard PostgreSQL configuration of a context, shared by runtime DI and EF Core design-time tooling, so the
/// migrations are generated against the same provider options the services run with.
/// </summary>
public static class PostgresDbContextOptionsBuilderExtensions
{
    /// <summary>
    /// The name of the EF Core migrations history table, the provider default.
    /// </summary>
    public const string MigrationsHistoryTableName = "__EFMigrationsHistory";

    /// <summary>
    /// Configures the context for PostgreSQL with the PostgreSQL naming, the retrying execution strategy and,
    /// optionally, the migrations history table in a schema of its own.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Every table, column, key, index and constraint is named in snake_case (<c>outbox_message</c>,
    /// <c>asp_net_users</c>, <c>user_id</c>), the PostgreSQL custom, so hand-written SQL and Dapper queries need no
    /// quoted identifiers. The convention also renames tables the libraries map themselves (ASP.NET Core Identity,
    /// OpenIddict, MassTransit), but not raw SQL such as an index filter, which must be written in snake_case. The
    /// migrations history table keeps the EF Core name <see cref="MigrationsHistoryTableName"/>. The names are lower-cased with the invariant culture, so they do not depend
    /// on the culture of the machine that generates the migrations.
    /// </para>
    /// <para>
    /// The retrying execution strategy treats every transient <c>NpgsqlException</c> and <see cref="TimeoutException"/>
    /// as worth another attempt. Among the server errors that covers connection failures, an unavailable server,
    /// <c>40001</c> (serialization_failure) and <c>40P01</c> (deadlock_detected), so a serializable transaction that
    /// PostgreSQL aborts runs again. A user-initiated transaction must then run inside
    /// <c>CreateExecutionStrategy().ExecuteAsync</c>, which repeats the whole block.
    /// </para>
    /// </remarks>
    /// <param name="optionsBuilder">The options builder of the context.</param>
    /// <param name="connectionString">The Npgsql connection string.</param>
    /// <param name="migrationsHistorySchema">
    /// The schema of the migrations history table, or <see langword="null"/> for the default <c>public</c> schema.
    /// Contexts that share a database keep their histories apart this way. EF Core creates the schema together with
    /// the table when it does not exist yet.
    /// </param>
    /// <param name="configureNpgsql">
    /// Optional further Npgsql options of the context, for example <c>npgsql =&gt; npgsql.UseNetTopologySuite()</c>.
    /// It runs after the standard options, so it can also override them. Pass the same one to the design-time factory
    /// (<see cref="PostgresDesignTimeDbContextFactory{TContext}.ConfigureNpgsql"/>), or the migrations would be
    /// generated against different options.
    /// </param>
    /// <returns>The same <paramref name="optionsBuilder"/> instance for chaining.</returns>
    public static DbContextOptionsBuilder UsePostgres(
        this DbContextOptionsBuilder optionsBuilder,
        string connectionString,
        string? migrationsHistorySchema = null,
        Action<NpgsqlDbContextOptionsBuilder>? configureNpgsql = null)
    {
        ArgumentNullException.ThrowIfNull(optionsBuilder);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        return optionsBuilder
            .UseNpgsql(connectionString, npgsql =>
            {
                if (migrationsHistorySchema is not null)
                {
                    npgsql.MigrationsHistoryTable(MigrationsHistoryTableName, migrationsHistorySchema);
                }

                npgsql.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorCodesToAdd: null);

                configureNpgsql?.Invoke(npgsql);
            })
            .UseSnakeCaseNamingConvention(CultureInfo.InvariantCulture);
    }
}
