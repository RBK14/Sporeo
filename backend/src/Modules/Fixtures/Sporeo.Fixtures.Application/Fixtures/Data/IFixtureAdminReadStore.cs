// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Fixtures.Queries.Common;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtureDetails;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtures;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Data;

/// <summary>
/// Read-model port for administrative fixture queries. Unlike <see cref="IFixtureReadStore"/>, it can expose soft-deleted records.
/// </summary>
public interface IFixtureAdminReadStore
{
    /// <summary>
    /// Queries a paged fixture list for administrators, ordered by start date descending.
    /// </summary>
    Task<PagedResult<AdminFixtureListItemReadModel>> GetAdminFixturesAsync(
        AdminFixtureFilters filters,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the administrative view of a fixture by identifier, including soft-deleted fixtures.
    /// </summary>
    Task<AdminFixtureDetailsReadModel?> GetAdminFixtureDetailsAsync(
        FixtureId fixtureId,
        CancellationToken cancellationToken = default);
}
