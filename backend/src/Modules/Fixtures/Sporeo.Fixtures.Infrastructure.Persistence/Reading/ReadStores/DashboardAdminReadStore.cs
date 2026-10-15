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
    private const string UpcomingCondition = "f.StartDate > @Now AND f.Status NOT IN @NotUpcomingStatuses";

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
                fx.Fixtures,
                fx.UpcomingFixtures,
                (SELECT COUNT(*) FROM Sports s WHERE s.IsDeleted = 0) AS Sports,
                lg.Leagues,
                (SELECT COUNT(*) FROM Seasons sea WHERE sea.IsDeleted = 0) AS Seasons,
                lg.MonitoredLeagues,
                (SELECT COUNT(*) FROM Venues v
                    WHERE v.IsDeleted = 0
                      AND (v.Latitude IS NULL OR v.GeocodingStatus <> @ResolvedGeocodingStatus)) AS VenuesNeedingReview,
                fx.ManuallyLockedFixtures,
                fx.PostponedOrCancelledFixtures
            FROM
                (SELECT
                    COUNT(*) AS Fixtures,
                    COALESCE(SUM(CASE WHEN {UpcomingCondition} THEN 1 ELSE 0 END), 0) AS UpcomingFixtures,
                    COALESCE(SUM(CASE WHEN f.IsManuallyEdited = 1 AND f.ExternalProviderName IS NOT NULL
                        THEN 1 ELSE 0 END), 0) AS ManuallyLockedFixtures,
                    COALESCE(SUM(CASE WHEN f.Status IN @PostponedOrCancelledStatuses
                        THEN 1 ELSE 0 END), 0) AS PostponedOrCancelledFixtures
                 FROM Fixtures f
                 WHERE f.IsDeleted = 0) fx
            CROSS JOIN
                (SELECT
                    COUNT(*) AS Leagues,
                    COALESCE(SUM(CASE WHEN l.IsMonitored = 1 THEN 1 ELSE 0 END), 0) AS MonitoredLeagues
                 FROM Leagues l
                 WHERE l.IsDeleted = 0) lg;

            SELECT TOP (@RecentFixturesLimit)
                f.Id,
                f.Name,
                f.StartDate,
                f.Status,
                s.Name AS SportName,
                l.Name AS LeagueName,
                f.ExternalProviderName,
                f.IsManuallyEdited,
                COALESCE(f.ModifiedOn, f.CreatedOn) AS LastChangedOn
            FROM Fixtures f
            INNER JOIN Sports s ON f.SportId = s.Id
            LEFT JOIN Leagues l ON f.LeagueId = l.Id
            WHERE f.IsDeleted = 0
            ORDER BY LastChangedOn DESC, f.Id ASC;

            SELECT
                s.Id AS SportId,
                s.Name AS SportName,
                COUNT(f.Id) AS Fixtures,
                COALESCE(SUM(CASE WHEN {UpcomingCondition} THEN 1 ELSE 0 END), 0) AS UpcomingFixtures
            FROM Sports s
            LEFT JOIN Fixtures f ON f.SportId = s.Id AND f.IsDeleted = 0
            WHERE s.IsDeleted = 0
            GROUP BY s.Id, s.Name
            ORDER BY s.Name ASC, s.Id ASC;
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
