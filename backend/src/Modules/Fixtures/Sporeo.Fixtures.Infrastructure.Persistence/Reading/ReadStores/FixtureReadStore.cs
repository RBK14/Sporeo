using Dapper;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Application.Fixtures.Queries.Common;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetFixtureDetails;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetNearbyFixtures;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Reading.ReadStores;

internal sealed class FixtureReadStore(ISqlConnectionFactory sqlConnectionFactory) : IFixtureReadStore
{
    public async Task<IReadOnlyList<NearbyFixtureListItemReadModel>> GetNearbyFixturesAsync(
        double latitude,
        double longitude,
        double radiusInMeters,
        FixtureFilters filters,
        int maxResults,
        CancellationToken cancellationToken = default)
    {
        using var connection = sqlConnectionFactory.CreateConnection();

        var parameters = new DynamicParameters();
        parameters.Add("Latitude", latitude);
        parameters.Add("Longitude", longitude);
        parameters.Add("RadiusInMeters", radiusInMeters);
        parameters.Add("MaxResults", maxResults);

        var whereClauses = new List<string>
        {
            "f.IsDeleted = 0",
            "s.IsDeleted = 0",
            "v.IsDeleted = 0",
            "v.Location.STDistance(@Origin) <= @RadiusInMeters"
        };

        FixtureFilterSql.Append(whereClauses, parameters, filters);
        var whereSql = string.Join(" AND ", whereClauses);

        // The limit keeps the soonest fixtures (by start date); the result is then ordered by distance.
        var sql = $"""
            DECLARE @Origin geography = geography::Point(@Latitude, @Longitude, 4326);

            WITH Soonest AS (
                SELECT TOP (@MaxResults)
                    f.Id,
                    f.Name,
                    f.StartDate,
                    s.Name AS SportName,
                    l.Name AS LeagueName,
                    v.Location.STDistance(@Origin) AS DistanceInMeters,
                    CAST(v.Latitude AS float) AS Latitude,
                    CAST(v.Longitude AS float) AS Longitude,
                    v.Name AS VenueName,
                    v.City AS VenueCity
                FROM Fixtures f
                INNER JOIN Venues v ON f.VenueId = v.Id
                INNER JOIN Sports s ON f.SportId = s.Id
                LEFT JOIN Leagues l ON f.LeagueId = l.Id AND l.IsDeleted = 0
                WHERE {whereSql}
                ORDER BY f.StartDate ASC, f.Id ASC
            )
            SELECT Id, Name, StartDate, SportName, LeagueName, DistanceInMeters, Latitude, Longitude, VenueName, VenueCity
            FROM Soonest
            ORDER BY DistanceInMeters ASC, StartDate ASC, Id ASC;
            """;

        var items = await connection.QueryAsync<NearbyFixtureListItemReadModel>(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

        return items.AsList();
    }

    public async Task<FixtureDetailsReadModel?> GetFixtureDetailsAsync(
        FixtureId fixtureId,
        CancellationToken cancellationToken = default)
    {
        using var connection = sqlConnectionFactory.CreateConnection();

        const string sql = """
            SELECT
                f.Id,
                f.Name,
                f.StartDate,
                f.Status,
                v.Id AS VenueRowId,
                v.Name AS VenueName,
                v.Street AS VenueStreet,
                v.City AS VenueCity,
                v.Country AS VenueCountry,
                CAST(v.Latitude AS float) AS VenueLatitude,
                CAST(v.Longitude AS float) AS VenueLongitude,
                spo.Id AS SportId,
                spo.Name AS SportName,
                l.Id AS LeagueId,
                l.Name AS LeagueName,
                sea.Id AS SeasonId,
                sea.Name AS SeasonName
            FROM Fixtures f
            LEFT JOIN Venues v ON f.VenueId = v.Id AND v.IsDeleted = 0
            INNER JOIN Sports spo ON f.SportId = spo.Id AND spo.IsDeleted = 0
            LEFT JOIN Leagues l ON f.LeagueId = l.Id AND l.IsDeleted = 0
            LEFT JOIN Seasons sea ON f.SeasonId = sea.Id AND sea.IsDeleted = 0
            WHERE f.Id = @FixtureId AND f.IsDeleted = 0
            """;

        var row = await connection.QuerySingleOrDefaultAsync<FixtureDetailsRow>(
            new CommandDefinition(sql, new { FixtureId = fixtureId }, cancellationToken: cancellationToken));

        return row is null ? null : MapFixtureDetails(row);
    }

    private sealed class FixtureDetailsRow
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = null!;
        public DateTimeOffset StartDate { get; init; }
        public FixtureStatus Status { get; init; }
        public Guid? VenueRowId { get; init; }
        public string? VenueName { get; init; }
        public string? VenueStreet { get; init; }
        public string? VenueCity { get; init; }
        public string? VenueCountry { get; init; }
        public double? VenueLatitude { get; init; }
        public double? VenueLongitude { get; init; }
        public Guid SportId { get; init; }
        public string SportName { get; init; } = null!;
        public Guid? LeagueId { get; init; }
        public string? LeagueName { get; init; }
        public Guid? SeasonId { get; init; }
        public string? SeasonName { get; init; }
    }

    private static FixtureDetailsReadModel MapFixtureDetails(FixtureDetailsRow row)
    {
        FixtureVenueReadModel? venue = row.VenueRowId is null
            ? null
            : new FixtureVenueReadModel(
                VenueId.FromValue(row.VenueRowId.Value),
                row.VenueName!,
                row.VenueStreet,
                row.VenueCity,
                row.VenueCountry,
                row.VenueLatitude,
                row.VenueLongitude);

        FixtureLeagueReadModel? league = row.LeagueId is null
            ? null
            : new FixtureLeagueReadModel(LeagueId.FromValue(row.LeagueId.Value), row.LeagueName!);

        FixtureSeasonReadModel? season = row.SeasonId is null
            ? null
            : new FixtureSeasonReadModel(SeasonId.FromValue(row.SeasonId.Value), row.SeasonName!);

        return new FixtureDetailsReadModel(
            FixtureId.FromValue(row.Id),
            row.Name,
            row.StartDate,
            row.Status,
            venue,
            new FixtureSportReadModel(SportId.FromValue(row.SportId), row.SportName),
            league,
            season);
    }
}
