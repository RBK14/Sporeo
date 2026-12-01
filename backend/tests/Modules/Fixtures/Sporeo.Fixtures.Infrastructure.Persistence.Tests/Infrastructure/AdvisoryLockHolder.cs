// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Npgsql;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing.Locking;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

/// <summary>
/// Holds the PostgreSQL advisory locks of aggregates in an open transaction on its own connection until disposed,
/// simulating a concurrent operation. The keys are derived exactly as the aggregate lock derives them.
/// </summary>
internal sealed class AdvisoryLockHolder : IAsyncDisposable
{
    private readonly NpgsqlConnection _connection;
    private readonly NpgsqlTransaction _transaction;
    private bool _disposed;

    private AdvisoryLockHolder(NpgsqlConnection connection, NpgsqlTransaction transaction)
    {
        _connection = connection;
        _transaction = transaction;
    }

    /// <summary>
    /// Takes the locks of the given aggregates and keeps them until the holder is disposed.
    /// </summary>
    /// <param name="databaseName">The test database.</param>
    /// <param name="kind">The kind of the aggregates: <c>sport</c>, <c>league</c> or <c>venue</c>.</param>
    /// <param name="ids">The ids of the aggregates.</param>
    public static async Task<AdvisoryLockHolder> StartAsync(string databaseName, string kind, params Guid[] ids)
    {
        var connection = new NpgsqlConnection(FixturesPostgresTestDatabase.CreateConnectionString(databaseName));
        await connection.OpenAsync();
        var transaction = await connection.BeginTransactionAsync();
        var holder = new AdvisoryLockHolder(connection, transaction);

        foreach (var id in ids)
        {
            await using var command = new NpgsqlCommand(
                "SELECT pg_advisory_xact_lock(hashtextextended(@resource, 0))", connection, transaction);
            command.Parameters.AddWithValue("resource", AggregateLockResource.Name(kind, id));
            await command.ExecuteNonQueryAsync();
        }

        return holder;
    }

    /// <summary>
    /// Tells whether the lock of an aggregate is free, by trying to take it on a separate connection without waiting.
    /// </summary>
    public static async Task<bool> IsFreeAsync(string databaseName, string kind, Guid id)
    {
        await using var connection = new NpgsqlConnection(FixturesPostgresTestDatabase.CreateConnectionString(databaseName));
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT pg_try_advisory_xact_lock(hashtextextended(@resource, 0))", connection, transaction);
        command.Parameters.AddWithValue("resource", AggregateLockResource.Name(kind, id));
        return (bool)(await command.ExecuteScalarAsync())!;
    }

    /// <summary>
    /// Sorts the ids by the lock key of their aggregates, the order in which the aggregate lock takes them.
    /// </summary>
    public static async Task<Guid[]> OrderByLockKeyAsync(string databaseName, string kind, IReadOnlyCollection<Guid> ids)
    {
        await using var connection = new NpgsqlConnection(FixturesPostgresTestDatabase.CreateConnectionString(databaseName));
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "SELECT id FROM unnest(@ids) AS id ORDER BY hashtextextended(@prefix || replace(id::text, '-', ''), 0)",
            connection);
        command.Parameters.AddWithValue("ids", ids.ToArray());
        command.Parameters.AddWithValue("prefix", AggregateLockResource.Prefix(kind));

        var sorted = new List<Guid>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            sorted.Add(reader.GetGuid(0));

        return sorted.ToArray();
    }

    /// <summary>
    /// Releases the locks by ending the transaction.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        _disposed = true;
        await _transaction.RollbackAsync();
        await _transaction.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
