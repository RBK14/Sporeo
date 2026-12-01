// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;
using Dapper;
using Sporeo.BuildingBlocks.Domain.Models;

namespace Sporeo.BuildingBlocks.Infrastructure.Persistence.Dapper;

/// <summary>
/// The Dapper settings of a read side over a PostgreSQL database configured with <c>UsePostgres</c>.
/// </summary>
public static class PostgresDapperConventions
{
    private static readonly ConcurrentDictionary<Type, byte> RegisteredTypedIds = new();

    private static int _utcDateTimeOffsetRegistered;

    /// <summary>
    /// Maps the snake_case columns to PascalCase members (<c>created_at</c> to <c>CreatedAt</c>) and registers
    /// <see cref="UtcDateTimeOffsetTypeHandler"/> for <see cref="DateTimeOffset"/> and its nullable form. Safe to call
    /// more than once.
    /// </summary>
    /// <remarks>
    /// The settings are process-wide, and Dapper caches the mapping of each query the first time it runs, so call it
    /// once at startup, before the first query, for example from the module registration of the read stores.
    /// Matching the names lets a query select <c>created_at</c> instead of aliasing every column
    /// (<c>created_at AS "CreatedAt"</c>). The typed identifier handlers are registered on their own, with
    /// <see cref="RegisterTypedId{TId}"/>.
    /// </remarks>
    public static void Register()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
        RegisterUtcDateTimeOffset();
    }

    /// <summary>
    /// Registers a Dapper type handler for <typeparamref name="TId"/> if one is not already registered.
    /// </summary>
    /// <typeparam name="TId">The strongly typed identifier type.</typeparam>
    /// <param name="factory">Factory that creates a typed ID from a GUID.</param>
    public static void RegisterTypedId<TId>(Func<Guid, TId> factory)
        where TId : TypedIdBase
    {
        ArgumentNullException.ThrowIfNull(factory);

        if (!RegisteredTypedIds.TryAdd(typeof(TId), 0))
        {
            return;
        }

        SqlMapper.AddTypeHandler(new TypedIdTypeHandler<TId>(factory));
    }

    // Dapper looks a parameter type up in its built-in type map before its handlers, and AddTypeHandler leaves the map
    // as it is, so without removing DateTimeOffset and its nullable form from the map first the handler would only ever
    // read values, and a parameter with a local offset would still reach Npgsql and fail.
    private static void RegisterUtcDateTimeOffset()
    {
        if (Interlocked.Exchange(ref _utcDateTimeOffsetRegistered, 1) == 1)
        {
            return;
        }

        SqlMapper.RemoveTypeMap(typeof(DateTimeOffset));
        SqlMapper.RemoveTypeMap(typeof(DateTimeOffset?));
        SqlMapper.AddTypeHandler(new UtcDateTimeOffsetTypeHandler());
    }
}
