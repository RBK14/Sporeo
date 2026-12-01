// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Data;
using Npgsql;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;

namespace Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;

/// <summary>
/// Creates the PostgreSQL connections of the read side from a shared <see cref="NpgsqlDataSource"/>.
/// </summary>
/// <remarks>
/// The data source is not disposed here: it belongs to whoever created it, the container when it is registered with
/// <see cref="PostgresServiceCollectionExtensions.AddPostgresSqlConnectionFactory"/>.
/// </remarks>
/// <param name="dataSource">The data source the connections are drawn from.</param>
public sealed class NpgsqlConnectionFactory(NpgsqlDataSource dataSource) : ISqlConnectionFactory
{
    private readonly NpgsqlDataSource _dataSource = dataSource ?? throw new ArgumentNullException(nameof(dataSource));

    /// <inheritdoc />
    public IDbConnection CreateConnection() => _dataSource.CreateConnection();
}
