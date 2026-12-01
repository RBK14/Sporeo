// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Application.Fixtures.Queries.Common;

namespace Sporeo.Fixtures.Application.Fixtures.Queries.GetNearbyFixtures;

/// <summary>
/// Query that retrieves the soonest fixtures near a geographic point, ordered by distance.
/// </summary>
/// <param name="Latitude">The latitude of the search origin in decimal degrees.</param>
/// <param name="Longitude">The longitude of the search origin in decimal degrees.</param>
/// <param name="RadiusInMeters">The search radius in meters. Must be greater than zero.</param>
/// <param name="Filters">Optional filters applied to the nearby fixture list.</param>
public sealed record GetNearbyFixturesQuery(
    double Latitude,
    double Longitude,
    double RadiusInMeters,
    FixtureFilters Filters) : IQuery<IReadOnlyList<NearbyFixtureListItemReadModel>>
{
    /// <summary>
    /// The maximum number of fixtures returned. The soonest ones are kept, so a crowded area still shows
    /// what happens next rather than the closest fixtures months ahead.
    /// </summary>
    public const int MaxResults = 500;
}
