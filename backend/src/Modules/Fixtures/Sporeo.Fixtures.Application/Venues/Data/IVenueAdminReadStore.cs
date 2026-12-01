// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Venues.Queries.GetAdminVenueDetails;
using Sporeo.Fixtures.Application.Venues.Queries.GetAdminVenues;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Venues.Data;

/// <summary>
/// Read-model port for administrative venue queries. Unlike <see cref="IVenueReadStore"/>, it can expose soft-deleted records.
/// </summary>
public interface IVenueAdminReadStore
{
    /// <summary>
    /// Queries a paged venue list for administrators, ordered by venue name.
    /// </summary>
    Task<PagedResult<AdminVenueListItemReadModel>> GetAdminVenuesAsync(
        AdminVenueFilters filters,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the administrative view of a venue by identifier, including soft-deleted venues.
    /// </summary>
    Task<AdminVenueDetailsReadModel?> GetAdminVenueDetailsAsync(
        VenueId venueId,
        CancellationToken cancellationToken = default);
}
