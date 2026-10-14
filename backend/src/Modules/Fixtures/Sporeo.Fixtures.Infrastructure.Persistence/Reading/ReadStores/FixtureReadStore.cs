using Dapper;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Application.Fixtures.Queries.Common;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetFixtureDetails;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetFixtures;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetNearbyFixtures;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Reading.ReadStores;

internal sealed class FixtureReadStore(ISqlConnectionFactory sqlConnectionFactory) : IFixtureReadStore
{
    public async Task<PagedResult<FixtureListItemReadModel>> GetFixturesAsync(
        FixtureFilters filters,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        using var connection = sqlConnectionFactory.CreateConnection();

        var parameters = new DynamicParameters();
        parameters.Add("Offset", pagination.Offset);
        parameters.Add("PageSize", pagination.PageSize);

        var whereClauses = new List<string>
        {
            "f.IsDeleted = 0",
            "s.IsDeleted = 0"
        };

        FixtureFilterSql.Append(whereClauses, parameters, filters);
        var whereSql = string.Join(" AND ", whereClauses);

        var sql = $"""
            SELECT COUNT(*)
            FROM fixtures f
            INNER JOIN sports s ON f.SportId = s.Id
            LEFT JOIN leagues l ON f.LeagueId = l.Id AND l.IsDeleted = 0
            WHERE {whereSql};

            SELECT
                f.Id,
                f.Name,
                f.StartDate,
                s.Name AS SportName,
                l.Name AS LeagueName
            FROM fixtures f
            INNER JOIN sports s ON f.SportId = s.Id
            LEFT JOIN leagues l ON f.LeagueId = l.Id AND l.IsDeleted = 0
            WHERE {whereSql}
            ORDER BY f.StartDate ASC, f.Id ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        using var multi = await connection.QueryMultipleAsync(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

        var totalCount = await multi.ReadFirstAsync<int>();
        var items = await multi.ReadAsync<FixtureListItemReadModel>();
        return new PagedResult<FixtureListItemReadModel>(items, totalCount, pagination);
    }

    public async Task<PagedResult<NearbyFixtureListItemReadModel>> GetNearbyFixturesAsync(
        double latitude,
        double longitude,
        double radiusInMeters,
        FixtureFilters filters,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        using var connection = sqlConnectionFactory.CreateConnection();

        var parameters = new DynamicParameters();
        parameters.Add("Latitude", latitude);
        parameters.Add("Longitude", longitude);
        parameters.Add("RadiusInMeters", radiusInMeters);
        parameters.Add("Offset", pagination.Offset);
        parameters.Add("PageSize", pagination.PageSize);

        var whereClauses = new List<string>
        {
            "f.IsDeleted = 0",
            "s.IsDeleted = 0",
            "v.IsDeleted = 0",
            "v.Location.STDistance(@Origin) <= @RadiusInMeters"
        };

        FixtureFilterSql.Append(whereClauses, parameters, filters);
        var whereSql = string.Join(" AND ", whereClauses);

        var sql = $"""
            DECLARE @Origin geography = geography::Point(@Latitude, @Longitude, 4326);

            SELECT COUNT(*)
            FROM fixtures f
            INNER JOIN venues v ON f.VenueId = v.Id
            INNER JOIN sports s ON f.SportId = s.Id
            LEFT JOIN leagues l ON f.LeagueId = l.Id AND l.IsDeleted = 0
            WHERE {whereSql};

            SELECT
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
            FROM fixtures f
            INNER JOIN venues v ON f.VenueId = v.Id
            INNER JOIN sports s ON f.SportId = s.Id
            LEFT JOIN leagues l ON f.LeagueId = l.Id AND l.IsDeleted = 0
            WHERE {whereSql}
            ORDER BY v.Location.STDistance(@Origin) ASC, f.StartDate ASC, f.Id ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        using var multi = await connection.QueryMultipleAsync(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

        var totalCount = await multi.ReadFirstAsync<int>();
        var items = await multi.ReadAsync<NearbyFixtureListItemReadModel>();
        return new PagedResult<NearbyFixtureListItemReadModel>(items, totalCount, pagination);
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
            FROM fixtures f
            LEFT JOIN venues v ON f.VenueId = v.Id AND v.IsDeleted = 0
            INNER JOIN sports spo ON f.SportId = spo.Id AND spo.IsDeleted = 0
            LEFT JOIN leagues l ON f.LeagueId = l.Id AND l.IsDeleted = 0
            LEFT JOIN seasons sea ON f.SeasonId = sea.Id AND sea.IsDeleted = 0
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
