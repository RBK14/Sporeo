using FluentAssertions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

[Collection(SqlServerCollection.Name)]
public sealed class NormalizeExternalProviderKeysMigrationSqlServerTests
{
    private const string DatabaseName = "SporeoFixturesProviderKeyMigrationTests";
    private const string LoadingDatabaseName = "SporeoFixturesProviderKeyLoadingTests";
    private const string PreviousMigration = "20261013101359_RemoveSeasonExternalProvider";

    [Fact]
    public async Task Migration_ReplacesTheProviderDisplayNameWithItsKey()
    {
        await using var provider = await SqlServerTestDatabase.CreateInitializedProviderAsync(DatabaseName);
        await using var scope = provider.CreateAsyncScope();
        var migrator = scope.ServiceProvider.GetRequiredService<FixturesDbContext>().GetService<IMigrator>();

        await migrator.MigrateAsync(PreviousMigration);

        var theSportsDbSportId = Guid.NewGuid();
        var otherSportId = Guid.NewGuid();
        var localSportId = Guid.NewGuid();
        var venueId = Guid.NewGuid();

        await using (var connection = await OpenAsync())
        {
            await using var insert = connection.CreateCommand();
            insert.CommandText = """
                INSERT INTO sports (Id, Name, ExternalProviderName, ExternalProviderId, CreatedOn, IsDeleted)
                VALUES
                    (@TheSportsDb, N'Rugby', N'TheSportsDB', N'rugby-1', SYSDATETIMEOFFSET(), 0),
                    (@Other, N'Cricket', N'other-provider', N'cricket-1', SYSDATETIMEOFFSET(), 0),
                    (@Local, N'Darts', NULL, NULL, SYSDATETIMEOFFSET(), 0);
                INSERT INTO venues (Id, Name, ExternalProviderName, ExternalProviderId, IsManuallyEdited, CreatedOn, IsDeleted, GeocodingStatus)
                VALUES (@Venue, N'Stadium', N'TheSportsDB', N'venue-1', 0, SYSDATETIMEOFFSET(), 1, N'Pending');
                """;
            insert.Parameters.AddWithValue("@TheSportsDb", theSportsDbSportId);
            insert.Parameters.AddWithValue("@Other", otherSportId);
            insert.Parameters.AddWithValue("@Local", localSportId);
            insert.Parameters.AddWithValue("@Venue", venueId);
            await insert.ExecuteNonQueryAsync();
        }

        await migrator.MigrateAsync();

        await using (var connection = await OpenAsync())
        {
            var sports = await ReadProvidersAsync(connection, "sports");
            sports[theSportsDbSportId].Should().Be("thesportsdb");
            sports[otherSportId].Should().Be("other-provider");
            sports[localSportId].Should().BeNull();

            (await ReadProvidersAsync(connection, "venues"))[venueId].Should().Be("thesportsdb");

            // Data seeded before the rollback was normalized again as well.
            foreach (var table in new[] { "sports", "leagues", "fixtures", "venues" })
                (await ReadProvidersAsync(connection, table)).Values.Should().NotContain("TheSportsDB");
        }
    }

    [Fact]
    public async Task Loading_ARowWrittenWithTheDisplayName_ShouldNormalizeItsKey()
    {
        await using var provider = await SqlServerTestDatabase.CreateInitializedProviderAsync(LoadingDatabaseName);
        var sportId = Guid.NewGuid();

        // A row written by code that still stored the display name, e.g. during a deployment.
        await using (var connection = await OpenAsync(LoadingDatabaseName))
        {
            await using var insert = connection.CreateCommand();
            insert.CommandText = """
                INSERT INTO sports (Id, Name, ExternalProviderName, ExternalProviderId, CreatedOn, IsDeleted)
                VALUES (@Id, N'Rugby', N'TheSportsDB', N'rugby-1', SYSDATETIMEOFFSET(), 0);
                """;
            insert.Parameters.AddWithValue("@Id", sportId);
            await insert.ExecuteNonQueryAsync();
        }

        await using var scope = provider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
        var sport = await dbContext.Sports.SingleAsync(s => s.Id == SportId.FromValue(sportId));

        sport.ExternalProviderKey!.Value.Should().Be("thesportsdb");
    }

    private static async Task<SqlConnection> OpenAsync(string databaseName = DatabaseName)
    {
        var connection = new SqlConnection(SqlServerTestDatabase.CreateConnectionString(databaseName));
        await connection.OpenAsync();
        return connection;
    }

    private static async Task<Dictionary<Guid, string?>> ReadProvidersAsync(SqlConnection connection, string table)
    {
        await using var select = connection.CreateCommand();
        select.CommandText = $"SELECT Id, ExternalProviderName FROM [{table}]";

        var providers = new Dictionary<Guid, string?>();
        await using var reader = await select.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            providers[reader.GetGuid(0)] = reader.IsDBNull(1) ? null : reader.GetString(1);

        return providers;
    }
}
