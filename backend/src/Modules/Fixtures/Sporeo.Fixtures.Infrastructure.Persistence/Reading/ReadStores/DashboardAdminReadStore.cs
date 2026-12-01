// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Dapper;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.BuildingBlocks.Domain.Time;
using Sporeo.Fixtures.Application.Common.ReadModels;
using Sporeo.Fixtures.Application.Dashboard.Data;
using Sporeo.Fixtures.Application.Dashboard.Queries.GetAdminDashboard;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.Enums;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Reading.ReadStores;

internal sealed class DashboardAdminReadStore(ISqlConnectionFactory sqlConnectionFactory) : IDashboardAdminReadStore
{
    // Upcoming means "will still take place": the start is in the future and the fixture is not cancelled or finished.
    private const string UpcomingCondition = "f.start_date > @Now AND NOT (f.status = ANY(@NotUpcomingStatuses))";

    public async Task<AdminDashboardReadModel> GetAdminDashboardAsync(
        int recentFixturesLimit,
        CancellationToken cancellationToken = default)
    {
        using var connection = sqlConnectionFactory.CreateConnection();

        var now = SystemTimeProvider.Now;

        var parameters = new DynamicParameters();
        parameters.Add("Now", now);
        parameters.Add("RecentFixturesLimit", recentFixturesLimit);
        parameters.Add("NotUpcomingStatuses", new[] { nameof(FixtureStatus.Cancelled), nameof(FixtureStatus.Finished) });
        parameters.Add("PostponedOrCancelledStatuses", new[] { nameof(FixtureStatus.Postponed), nameof(FixtureStatus.Cancelled) });
        parameters.Add("ResolvedGeocodingStatus", nameof(GeocodingStatus.Resolved));

        // Fixture and league counters use conditional sums, so each table is scanned once; SUM over no rows is NULL.
        var sql = $"""
            SELECT
                fx.fixtures,
                fx.upcoming_fixtures,
                (SELECT COUNT(*)::int FROM sports s WHERE NOT s.is_deleted) AS sports,
                lg.leagues,
                (SELECT COUNT(*)::int FROM seasons sea WHERE NOT sea.is_deleted) AS seasons,
                lg.monitored_leagues,
                (SELECT COUNT(*)::int FROM venues v
                    WHERE NOT v.is_deleted
                      AND (v.latitude IS NULL OR v.geocoding_status <> @ResolvedGeocodingStatus)) AS venues_needing_review,
                fx.manually_locked_fixtures,
                fx.postponed_or_cancelled_fixtures
            FROM
                (SELECT
                    COUNT(*)::int AS fixtures,
                    COALESCE(SUM(CASE WHEN {UpcomingCondition} THEN 1 ELSE 0 END), 0)::int AS upcoming_fixtures,
                    COALESCE(SUM(CASE WHEN f.is_manually_edited AND f.external_provider_key IS NOT NULL
                        THEN 1 ELSE 0 END), 0)::int AS manually_locked_fixtures,
                    COALESCE(SUM(CASE WHEN f.status = ANY(@PostponedOrCancelledStatuses)
                        THEN 1 ELSE 0 END), 0)::int AS postponed_or_cancelled_fixtures
                 FROM fixtures f
                 WHERE NOT f.is_deleted) fx
            CROSS JOIN
                (SELECT
                    COUNT(*)::int AS leagues,
                    COALESCE(SUM(CASE WHEN l.is_monitored THEN 1 ELSE 0 END), 0)::int AS monitored_leagues
                 FROM leagues l
                 WHERE NOT l.is_deleted) lg;

            SELECT
                f.id,
                f.name,
                f.start_date,
                f.status,
                s.name AS sport_name,
                l.name AS league_name,
                f.external_provider_key AS external_provider_name,
                f.is_manually_edited,
                COALESCE(f.modified_on, f.created_on) AS last_changed_on
            FROM fixtures f
            INNER JOIN sports s ON f.sport_id = s.id
            LEFT JOIN leagues l ON f.league_id = l.id
            WHERE NOT f.is_deleted
            ORDER BY last_changed_on DESC, f.id ASC
            LIMIT @RecentFixturesLimit;

            SELECT
                s.id AS sport_id,
                s.name AS sport_name,
                COUNT(f.id)::int AS fixtures,
                COALESCE(SUM(CASE WHEN {UpcomingCondition} THEN 1 ELSE 0 END), 0)::int AS upcoming_fixtures
            FROM sports s
            LEFT JOIN fixtures f ON f.sport_id = s.id AND NOT f.is_deleted
            WHERE NOT s.is_deleted
            GROUP BY s.id, s.name
            ORDER BY s.name ASC, s.id ASC;
            """;

        using var multi = await connection.QueryMultipleAsync(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

        var counters = await multi.ReadSingleAsync<AdminDashboardCountersRow>();
        var recentFixtures = await multi.ReadAsync<AdminDashboardRecentFixtureRow>();
        var fixturesBySport = await multi.ReadAsync<AdminDashboardSportFixturesRow>();

        return new AdminDashboardReadModel(
            MapCounters(counters),
            recentFixtures.Select(MapRecentFixture).ToList(),
            fixturesBySport.Select(MapSportFixtures).ToList(),
            now);
    }

    private sealed class AdminDashboardCountersRow
    {
        public int Fixtures { get; init; }
        public int UpcomingFixtures { get; init; }
        public int Sports { get; init; }
        public int Leagues { get; init; }
        public int Seasons { get; init; }
        public int MonitoredLeagues { get; init; }
        public int VenuesNeedingReview { get; init; }
        public int ManuallyLockedFixtures { get; init; }
        public int PostponedOrCancelledFixtures { get; init; }
    }

    private sealed class AdminDashboardRecentFixtureRow
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = null!;
        public DateTimeOffset StartDate { get; init; }
        public FixtureStatus Status { get; init; }
        public string SportName { get; init; } = null!;
        public string? LeagueName { get; init; }
        public string? ExternalProviderName { get; init; }
        public bool IsManuallyEdited { get; init; }
        public DateTimeOffset LastChangedOn { get; init; }
    }

    private sealed class AdminDashboardSportFixturesRow
    {
        public Guid SportId { get; init; }
        public string SportName { get; init; } = null!;
        public int Fixtures { get; init; }
        public int UpcomingFixtures { get; init; }
    }

    private static AdminDashboardCountersReadModel MapCounters(AdminDashboardCountersRow row) =>
        new(
            row.Fixtures,
            row.UpcomingFixtures,
            row.Sports,
            row.Leagues,
            row.Seasons,
            row.MonitoredLeagues,
            row.VenuesNeedingReview,
            row.ManuallyLockedFixtures,
            row.PostponedOrCancelledFixtures);

    private static AdminDashboardRecentFixtureReadModel MapRecentFixture(AdminDashboardRecentFixtureRow row) =>
        new(
            FixtureId.FromValue(row.Id),
            row.Name,
            row.StartDate,
            row.Status,
            row.SportName,
            row.LeagueName,
            SyncStateResolver.Resolve(row.ExternalProviderName, row.IsManuallyEdited),
            row.LastChangedOn);

    private static AdminDashboardSportFixturesReadModel MapSportFixtures(AdminDashboardSportFixturesRow row) =>
        new(
            SportId.FromValue(row.SportId),
            row.SportName,
            row.Fixtures,
            row.UpcomingFixtures);
}
