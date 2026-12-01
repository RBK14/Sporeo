// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Npgsql;
using Testcontainers.PostgreSql;

namespace Sporeo.Testing.Postgres;

/// <summary>
/// Gives tests their own PostgreSQL databases on one container per test process, started on first use in Docker.
/// </summary>
/// <remarks>
/// The container runs PostGIS on the same PostgreSQL major version as the services, because Fixtures stores its
/// venue locations with PostGIS types. The other services never create the extension, so for them it is plain
/// PostgreSQL, and every service shares the one container.
/// </remarks>
public static class PostgresTestDatabase
{
    private const string Image = "postgis/postgis:18-3.6-alpine";

    // The container is never disposed here: the Testcontainers resource reaper removes it when the test process exits.
    private static readonly Lazy<Task<PostgreSqlContainer>> Container =
        new(StartContainerAsync, LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>
    /// Starts the shared container on first call and fails with a clear message when Docker is not running.
    /// </summary>
    public static Task EnsureAvailableAsync() => Container.Value;

    /// <summary>
    /// Starts the shared container on first call and drops <paramref name="databaseName"/> if it exists, so the test
    /// starts from an empty server; EF Core migrations create the database again.
    /// </summary>
    /// <param name="databaseName">The database name, unique per test class so test classes do not collide.</param>
    /// <returns>The connection string of the database.</returns>
    public static async Task<string> PrepareDatabaseAsync(string databaseName)
    {
        await EnsureAvailableAsync();
        await RecreateDatabaseAsync(databaseName);

        return CreateConnectionString(databaseName);
    }

    /// <summary>
    /// Creates the connection string of a database on the test server.
    /// </summary>
    /// <param name="databaseName">The database name, unique per test class so test classes do not collide.</param>
    /// <exception cref="InvalidOperationException">Thrown before <see cref="EnsureAvailableAsync"/> has completed.</exception>
    public static string CreateConnectionString(string databaseName) =>
        new NpgsqlConnectionStringBuilder(StartedContainer.GetConnectionString()) { Database = databaseName }.ConnectionString;

    /// <summary>
    /// Drops the database if it exists, so the test starts from an empty server; EF Core migrations create it again.
    /// </summary>
    /// <param name="databaseName">The database to drop.</param>
    public static async Task RecreateDatabaseAsync(string databaseName)
    {
        await using var connection = new NpgsqlConnection(CreateConnectionString("postgres"));
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"""DROP DATABASE IF EXISTS "{databaseName.Replace("\"", "\"\"")}" WITH (FORCE)""";
        await command.ExecuteNonQueryAsync();

        // WITH (FORCE) kills the idle connections the Npgsql pool still holds to the dropped database;
        // without clearing them, the next test would draw a dead connection (57P01).
        NpgsqlConnection.ClearAllPools();
    }

    private static PostgreSqlContainer StartedContainer =>
        Container.IsValueCreated && Container.Value.IsCompletedSuccessfully
            ? Container.Value.Result
            : throw new InvalidOperationException(
                $"The PostgreSQL test container is not running. Await {nameof(EnsureAvailableAsync)} first.");

    private static async Task<PostgreSqlContainer> StartContainerAsync()
    {
        var container = new PostgreSqlBuilder(Image).Build();

        try
        {
            await container.StartAsync();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Docker is required for these tests: the PostgreSQL container ({Image}) could not be started.", ex);
        }

        return container;
    }
}
