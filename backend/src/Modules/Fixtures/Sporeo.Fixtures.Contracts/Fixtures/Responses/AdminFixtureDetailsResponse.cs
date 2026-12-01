// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Contracts.Common;

namespace Sporeo.Fixtures.Contracts.Fixtures.Responses;

/// <summary>
/// Full administrative view of a fixture, including synchronization state, audit history, and relations.
/// </summary>
/// <param name="Id">The fixture identifier.</param>
/// <param name="Name">The fixture display name.</param>
/// <param name="StartDate">The scheduled start date and time.</param>
/// <param name="Status">The current lifecycle status of the fixture.</param>
/// <param name="Sync">External provider linkage and synchronization state.</param>
/// <param name="Audit">Audit and soft-delete metadata.</param>
/// <param name="Sport">The sport to which the fixture belongs.</param>
/// <param name="League">The league to which the fixture belongs, if assigned.</param>
/// <param name="Season">The season to which the fixture belongs, if assigned.</param>
/// <param name="Venue">The assigned venue, if any.</param>
public sealed record AdminFixtureDetailsResponse(
    Guid Id,
    string Name,
    DateTimeOffset StartDate,
    string Status,
    AdminFixtureSyncResponse Sync,
    AuditInfoResponse Audit,
    AdminFixtureSportResponse Sport,
    AdminFixtureLeagueResponse? League,
    AdminFixtureSeasonResponse? Season,
    AdminFixtureVenueResponse? Venue);

/// <summary>
/// External provider linkage and synchronization state of a fixture.
/// </summary>
/// <param name="ExternalProvider">The provider identity, or null for locally created fixtures.</param>
/// <param name="IsManuallyEdited">Indicates whether the fixture is locked from synchronization by a manual edit.</param>
/// <param name="State">The synchronization state (Synced, ManuallyLocked, LocalOnly).</param>
public sealed record AdminFixtureSyncResponse(
    ExternalProviderResponse? ExternalProvider,
    bool IsManuallyEdited,
    string State);

/// <summary>
/// Sport summary included in admin fixture details.
/// </summary>
/// <param name="Id">The sport identifier.</param>
/// <param name="Name">The sport display name.</param>
/// <param name="IsDeleted">Indicates whether the sport is soft-deleted.</param>
public sealed record AdminFixtureSportResponse(Guid Id, string Name, bool IsDeleted);

/// <summary>
/// League summary included in admin fixture details.
/// </summary>
/// <param name="Id">The league identifier.</param>
/// <param name="Name">The league display name.</param>
/// <param name="IsMonitored">Indicates whether the league is monitored by synchronization processes.</param>
/// <param name="IsDeleted">Indicates whether the league is soft-deleted.</param>
public sealed record AdminFixtureLeagueResponse(Guid Id, string Name, bool IsMonitored, bool IsDeleted);

/// <summary>
/// Season summary included in admin fixture details.
/// </summary>
/// <param name="Id">The season identifier.</param>
/// <param name="Name">The season display name.</param>
/// <param name="IsCurrent">Indicates whether the season is the current season of its league.</param>
/// <param name="IsDeleted">Indicates whether the season is soft-deleted.</param>
public sealed record AdminFixtureSeasonResponse(Guid Id, string Name, bool IsCurrent, bool IsDeleted);

/// <summary>
/// Venue summary included in admin fixture details.
/// </summary>
/// <param name="Id">The venue identifier.</param>
/// <param name="Name">The venue display name.</param>
/// <param name="Street">The street line of the venue address, if specified.</param>
/// <param name="City">The city of the venue address, if specified.</param>
/// <param name="Country">The country of the venue address, if specified.</param>
/// <param name="Latitude">The venue latitude in decimal degrees, if specified.</param>
/// <param name="Longitude">The venue longitude in decimal degrees, if specified.</param>
/// <param name="GeocodingStatus">The outcome of resolving the venue coordinates (Pending, Resolved, NotFound, Failed).</param>
/// <param name="IsDeleted">Indicates whether the venue is soft-deleted.</param>
public sealed record AdminFixtureVenueResponse(
    Guid Id,
    string Name,
    string? Street,
    string? City,
    string? Country,
    double? Latitude,
    double? Longitude,
    string GeocodingStatus,
    bool IsDeleted);
