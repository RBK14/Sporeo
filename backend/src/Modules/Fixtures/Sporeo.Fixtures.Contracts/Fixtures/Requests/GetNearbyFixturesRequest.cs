// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Fixtures.Requests;

/// <summary>
/// Query parameters for listing fixtures near a geographic point.
/// </summary>
/// <param name="Latitude">The latitude of the search origin in decimal degrees.</param>
/// <param name="Longitude">The longitude of the search origin in decimal degrees.</param>
/// <param name="RadiusInMeters">The search radius in meters. Must be greater than zero.</param>
/// <param name="SportId">When set, only fixtures for the specified sport are returned.</param>
/// <param name="LeagueId">When set, only fixtures for the specified league are returned.</param>
/// <param name="DateFrom">When set, only fixtures that start on or after this instant are returned.</param>
/// <param name="DateTo">When set, only fixtures that start on or before this instant are returned.</param>
/// <param name="Statuses">When non-empty, only fixtures in one of the specified statuses are returned (Scheduled, Live, Postponed, Cancelled, Finished, Unknown). Accepts repeated parameters and comma-separated lists.</param>
public sealed record GetNearbyFixturesRequest(
    double Latitude,
    double Longitude,
    double RadiusInMeters,
    Guid? SportId = null,
    Guid? LeagueId = null,
    DateTimeOffset? DateFrom = null,
    DateTimeOffset? DateTo = null,
    string[]? Statuses = null);
