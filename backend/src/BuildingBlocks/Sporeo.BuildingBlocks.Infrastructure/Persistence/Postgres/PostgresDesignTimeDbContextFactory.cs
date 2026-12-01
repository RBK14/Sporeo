// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;

namespace Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;

/// <summary>
/// Base of the design-time factories for EF Core tools (<c>dotnet ef migrations</c>) of PostgreSQL contexts.
/// Prefers <c>ConnectionStrings__{name}</c> when set; otherwise uses a local placeholder that is never used for a live
/// connection during <c>migrations add</c> / <c>script</c>. The context is configured with
/// <see cref="PostgresDbContextOptionsBuilderExtensions.UsePostgres"/>, the same as at runtime.
/// </summary>
/// <remarks>
/// The tools only find a public non-abstract factory with a parameterless constructor in the assembly of the context,
/// so each context keeps a sealed one of its own that passes its names to this constructor. A context with further
/// Npgsql options at runtime, such as NetTopologySuite, overrides <see cref="ConfigureNpgsql"/> with the same ones.
/// </remarks>
/// <typeparam name="TContext">The context the factory creates.</typeparam>
/// <param name="connectionStringName">The name of the runtime connection string, for example <c>location-db</c>.</param>
/// <param name="databaseName">The database of the placeholder connection string.</param>
/// <param name="migrationsHistorySchema">
/// The schema of the migrations history table, the same as at runtime, or <see langword="null"/> for <c>public</c>.
/// </param>
public abstract class PostgresDesignTimeDbContextFactory<TContext>(
    string connectionStringName,
    string databaseName,
    string? migrationsHistorySchema = null) : IDesignTimeDbContextFactory<TContext>
    where TContext : DbContext
{
    /// <inheritdoc />
    public TContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable($"ConnectionStrings__{connectionStringName}")
            ?? $"Host=localhost;Database={databaseName};Username=postgres;Password=postgres";

        var optionsBuilder = new DbContextOptionsBuilder<TContext>();
        optionsBuilder.UsePostgres(connectionString, migrationsHistorySchema, ConfigureNpgsql);

        return Create(optionsBuilder.Options);
    }

    /// <summary>
    /// Adds the further Npgsql options the context is registered with at runtime (the <c>configureNpgsql</c> of
    /// <see cref="PostgresDbContextOptionsBuilderExtensions.UsePostgres"/>), so the migrations see the same model.
    /// Adds nothing by default.
    /// </summary>
    /// <param name="npgsql">The Npgsql options of the context.</param>
    protected virtual void ConfigureNpgsql(NpgsqlDbContextOptionsBuilder npgsql)
    {
    }

    /// <summary>
    /// Creates the context with the design-time options.
    /// </summary>
    /// <param name="options">The PostgreSQL options of the context.</param>
    /// <returns>The new context.</returns>
    protected abstract TContext Create(DbContextOptions<TContext> options);
}
