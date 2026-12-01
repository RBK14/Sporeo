// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Dashboard.Responses;

/// <summary>
/// Aggregated data shown on the administration panel dashboard. Soft-deleted records are never counted.
/// </summary>
/// <param name="Counters">Record counts shown as dashboard tiles.</param>
/// <param name="RecentFixtures">The most recently created or modified fixtures, newest first.</param>
/// <param name="FixturesBySport">Fixture counts for every non-deleted sport, ordered by sport name.</param>
/// <param name="GeneratedOn">The instant the aggregates were computed; upcoming fixtures start after it.</param>
public sealed record AdminDashboardResponse(
    AdminDashboardCountersResponse Counters,
    IReadOnlyList<AdminDashboardRecentFixtureResponse> RecentFixtures,
    IReadOnlyList<AdminDashboardSportFixturesResponse> FixturesBySport,
    DateTimeOffset GeneratedOn);

/// <summary>
/// Record counts shown as dashboard tiles.
/// </summary>
/// <param name="Fixtures">The number of fixtures.</param>
/// <param name="UpcomingFixtures">The number of fixtures that start in the future and are neither cancelled nor finished.</param>
/// <param name="Sports">The number of sports.</param>
/// <param name="Leagues">The number of leagues.</param>
/// <param name="Seasons">The number of seasons.</param>
/// <param name="MonitoredLeagues">The number of leagues monitored for synchronization.</param>
/// <param name="VenuesNeedingReview">The number of venues without coordinates or whose geocoding is not resolved.</param>
/// <param name="ManuallyLockedFixtures">The number of provider-linked fixtures locked from synchronization by a manual edit (sync state ManuallyLocked).</param>
/// <param name="PostponedOrCancelledFixtures">The number of postponed or cancelled fixtures.</param>
public sealed record AdminDashboardCountersResponse(
    int Fixtures,
    int UpcomingFixtures,
    int Sports,
    int Leagues,
    int Seasons,
    int MonitoredLeagues,
    int VenuesNeedingReview,
    int ManuallyLockedFixtures,
    int PostponedOrCancelledFixtures);

/// <summary>
/// A recently created or modified fixture shown on the dashboard.
/// </summary>
/// <param name="Id">The fixture identifier.</param>
/// <param name="Name">The fixture display name.</param>
/// <param name="StartDate">The scheduled start date and time.</param>
/// <param name="Status">The current lifecycle status of the fixture.</param>
/// <param name="SportName">The display name of the fixture sport.</param>
/// <param name="LeagueName">The display name of the fixture league, if assigned.</param>
/// <param name="SyncState">The synchronization state (Synced, ManuallyLocked, LocalOnly).</param>
/// <param name="LastChangedOn">The date and time of the last modification, or of creation if never modified.</param>
public sealed record AdminDashboardRecentFixtureResponse(
    Guid Id,
    string Name,
    DateTimeOffset StartDate,
    string Status,
    string SportName,
    string? LeagueName,
    string SyncState,
    DateTimeOffset LastChangedOn);

/// <summary>
/// Fixture counts of a single sport.
/// </summary>
/// <param name="SportId">The sport identifier.</param>
/// <param name="SportName">The sport display name.</param>
/// <param name="Fixtures">The number of fixtures of the sport.</param>
/// <param name="UpcomingFixtures">The number of upcoming fixtures of the sport.</param>
public sealed record AdminDashboardSportFixturesResponse(
    Guid SportId,
    string SportName,
    int Fixtures,
    int UpcomingFixtures);
