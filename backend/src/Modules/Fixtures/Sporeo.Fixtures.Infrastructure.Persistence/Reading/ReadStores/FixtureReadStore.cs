// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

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
            "NOT f.is_deleted",
            "NOT s.is_deleted",
            "NOT v.is_deleted",
            "v.location IS NOT NULL",
            "ST_DWithin(v.location, o.point, @RadiusInMeters)"
        };

        FixtureFilterSql.Append(whereClauses, parameters, filters);
        var whereSql = string.Join(" AND ", whereClauses);

        // The limit keeps the soonest fixtures (by start date); the result is then ordered by distance.
        var sql = $"""
            WITH origin AS (
                SELECT ST_SetSRID(ST_MakePoint(@Longitude, @Latitude), 4326)::geography AS point
            ),
            soonest AS (
                SELECT
                    f.id,
                    f.name,
                    f.start_date,
                    s.name AS sport_name,
                    l.name AS league_name,
                    ST_Distance(v.location, o.point) AS distance_in_meters,
                    v.latitude::double precision AS latitude,
                    v.longitude::double precision AS longitude,
                    v.name AS venue_name,
                    v.city AS venue_city
                FROM fixtures f
                INNER JOIN venues v ON f.venue_id = v.id
                INNER JOIN sports s ON f.sport_id = s.id
                LEFT JOIN leagues l ON f.league_id = l.id AND NOT l.is_deleted
                CROSS JOIN origin o
                WHERE {whereSql}
                ORDER BY f.start_date ASC, f.id ASC
                LIMIT @MaxResults
            )
            SELECT id, name, start_date, sport_name, league_name, distance_in_meters, latitude, longitude, venue_name, venue_city
            FROM soonest
            ORDER BY distance_in_meters ASC, start_date ASC, id ASC;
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
                f.id,
                f.name,
                f.start_date,
                f.status,
                v.id AS venue_row_id,
                v.name AS venue_name,
                v.street AS venue_street,
                v.city AS venue_city,
                v.country AS venue_country,
                v.latitude::double precision AS venue_latitude,
                v.longitude::double precision AS venue_longitude,
                spo.id AS sport_id,
                spo.name AS sport_name,
                l.id AS league_id,
                l.name AS league_name,
                sea.id AS season_id,
                sea.name AS season_name
            FROM fixtures f
            LEFT JOIN venues v ON f.venue_id = v.id AND NOT v.is_deleted
            INNER JOIN sports spo ON f.sport_id = spo.id AND NOT spo.is_deleted
            LEFT JOIN leagues l ON f.league_id = l.id AND NOT l.is_deleted
            LEFT JOIN seasons sea ON f.season_id = sea.id AND NOT sea.is_deleted
            WHERE f.id = @FixtureId AND NOT f.is_deleted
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
