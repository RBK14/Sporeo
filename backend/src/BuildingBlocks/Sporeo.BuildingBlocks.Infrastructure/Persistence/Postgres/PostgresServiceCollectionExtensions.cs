// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;

namespace Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;

/// <summary>
/// Registers the PostgreSQL databases of a service: its EF Core contexts and the connections of its read side.
/// </summary>
public static class PostgresServiceCollectionExtensions
{
    /// <summary>
    /// Adds <typeparamref name="TContext"/> configured with
    /// <see cref="PostgresDbContextOptionsBuilderExtensions.UsePostgres"/> over the connection string
    /// <paramref name="connectionStringName"/>, read and checked right away, so a misconfigured host does not start.
    /// </summary>
    /// <typeparam name="TContext">The context to register.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration containing the connection string.</param>
    /// <param name="connectionStringName">The name of the connection string, for example <c>location-db</c>.</param>
    /// <param name="migrationsHistorySchema">
    /// The schema of the migrations history table, or <see langword="null"/> for the default <c>public</c> schema.
    /// </param>
    /// <param name="configure">
    /// Optional further options of the context, applied after the PostgreSQL ones, for example its interceptors
    /// resolved from the service provider.
    /// </param>
    /// <param name="configureNpgsql">
    /// Optional further Npgsql options, for example <c>npgsql =&gt; npgsql.UseNetTopologySuite()</c>; the design-time
    /// factory of the context must add the same ones.
    /// </param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the connection string is missing or blank.</exception>
    public static IServiceCollection AddPostgresDbContext<TContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        string connectionStringName,
        string? migrationsHistorySchema = null,
        Action<IServiceProvider, DbContextOptionsBuilder>? configure = null,
        Action<NpgsqlDbContextOptionsBuilder>? configureNpgsql = null)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(services);

        var connectionString = configuration.GetRequiredConnectionString(connectionStringName);

        services.AddDbContext<TContext>((serviceProvider, options) =>
        {
            options.UsePostgres(connectionString, migrationsHistorySchema, configureNpgsql);
            configure?.Invoke(serviceProvider, options);
        });

        return services;
    }

    /// <summary>
    /// Adds <see cref="ISqlConnectionFactory"/> over the connection string <paramref name="connectionStringName"/>,
    /// read and checked right away, for the read side that queries the database with Dapper.
    /// </summary>
    /// <remarks>
    /// The connections come from one <see cref="NpgsqlDataSource"/>, which holds the connection pool. It is registered
    /// as a singleton created by a factory, so the container owns it and disposes it, with the pool, on shutdown. It
    /// is keyed by <paramref name="connectionStringName"/> rather than registered as the only data source, so it
    /// never stands in for another one a library resolves from the container without a key.
    /// </remarks>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration containing the connection string.</param>
    /// <param name="connectionStringName">The name of the connection string, for example <c>fixtures-db</c>.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the connection string is missing or blank.</exception>
    public static IServiceCollection AddPostgresSqlConnectionFactory(
        this IServiceCollection services,
        IConfiguration configuration,
        string connectionStringName)
    {
        ArgumentNullException.ThrowIfNull(services);

        var connectionString = configuration.GetRequiredConnectionString(connectionStringName);

        services.AddKeyedSingleton(connectionStringName, (_, _) => NpgsqlDataSource.Create(connectionString));
        services.AddSingleton<ISqlConnectionFactory>(serviceProvider =>
            new NpgsqlConnectionFactory(serviceProvider.GetRequiredKeyedService<NpgsqlDataSource>(connectionStringName)));

        return services;
    }
}
