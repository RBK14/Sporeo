// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Npgsql;
using Sporeo.Fixtures.Infrastructure.Persistence;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

[Collection(FixturesPostgresCollection.Name)]
public sealed class LeagueActiveMonitoredIndexPostgresTests
{
    private const string DatabaseName = "sporeo_fixtures_league_index_tests";

    [Fact]
    public async Task Migration_CreatesActiveMonitoredIndex_FilteredByMonitoredAndNotDeleted()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync(DatabaseName);

        await using var connection = new NpgsqlConnection(FixturesPostgresTestDatabase.CreateConnectionString(DatabaseName));
        await connection.OpenAsync();

        await using var newIndexCommand = new NpgsqlCommand("""
            SELECT a.attname, pg_get_expr(i.indpred, i.indrelid)
            FROM pg_index AS i
            INNER JOIN pg_class AS c ON c.oid = i.indexrelid
            INNER JOIN pg_class AS t ON t.oid = i.indrelid
            INNER JOIN pg_attribute AS a ON a.attrelid = t.oid AND a.attnum = ANY (i.indkey)
            WHERE t.relname = 'leagues' AND c.relname = 'ix_leagues_active_monitored_sport_id'
            """, connection);

        await using (var reader = await newIndexCommand.ExecuteReaderAsync())
        {
            (await reader.ReadAsync()).Should().BeTrue();
            reader.GetString(0).Should().Be("sport_id");
            reader.GetString(1).Should().Contain("is_monitored").And.Contain("is_deleted");
            (await reader.ReadAsync()).Should().BeFalse();
        }

        await using var fkIndexCommand = new NpgsqlCommand("""
            SELECT indexname FROM pg_indexes WHERE tablename = 'leagues' AND indexname = 'ix_leagues_sport_id'
            """, connection);
        ((string?)await fkIndexCommand.ExecuteScalarAsync()).Should().Be("ix_leagues_sport_id");
    }
}
