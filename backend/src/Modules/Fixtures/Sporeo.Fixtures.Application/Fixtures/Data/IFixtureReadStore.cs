// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Application.Fixtures.Queries.Common;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetFixtureDetails;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetNearbyFixtures;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Data;

/// <summary>
/// Read-model port for fixture list and detail queries.
/// </summary>
public interface IFixtureReadStore
{
    /// <summary>
    /// Queries the <paramref name="maxResults"/> soonest fixtures within the radius, ordered by distance.
    /// </summary>
    Task<IReadOnlyList<NearbyFixtureListItemReadModel>> GetNearbyFixturesAsync(
        double latitude,
        double longitude,
        double radiusInMeters,
        FixtureFilters filters,
        int maxResults,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets fixture details by identifier.
    /// </summary>
    Task<FixtureDetailsReadModel?> GetFixtureDetailsAsync(
        FixtureId fixtureId,
        CancellationToken cancellationToken = default);
}
