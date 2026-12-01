// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Application.Pagination;

namespace Sporeo.Fixtures.Application.Venues.Queries.GetAdminVenues;

/// <summary>
/// Query that retrieves a paginated list of venues for the administration panel, e.g. venues missing coordinates or with geocoding errors.
/// </summary>
/// <param name="Pagination">Paging parameters for the result set.</param>
/// <param name="Filters">Optional filters applied to the venue list.</param>
public sealed record GetAdminVenuesQuery(
    PaginationParams Pagination,
    AdminVenueFilters Filters) : IQuery<PagedResult<AdminVenueListItemReadModel>>;
