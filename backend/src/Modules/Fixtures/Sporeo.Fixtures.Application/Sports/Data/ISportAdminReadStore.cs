// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Sports.Queries.GetAdminSportDetails;
using Sporeo.Fixtures.Application.Sports.Queries.GetAdminSports;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Application.Sports.Data;

/// <summary>
/// Read-only access to sport data for the administration panel, including soft-deleted records.
/// </summary>
public interface ISportAdminReadStore
{
    /// <summary>
    /// Retrieves a page of sports matching the specified filters.
    /// </summary>
    /// <param name="filters">Optional filters applied to the sport list.</param>
    /// <param name="pagination">Paging parameters for the result set.</param>
    /// <param name="cancellationToken">A token to observe while waiting for the task to complete.</param>
    /// <returns>A page of admin sport summaries.</returns>
    Task<PagedResult<AdminSportListItemReadModel>> GetAdminSportsAsync(
        AdminSportFilters filters,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the administrative view of a sport, including soft-deleted sports.
    /// </summary>
    /// <param name="sportId">The identifier of the sport.</param>
    /// <param name="cancellationToken">A token to observe while waiting for the task to complete.</param>
    /// <returns>The sport details, or <see langword="null"/> when the sport does not exist.</returns>
    Task<AdminSportDetailsReadModel?> GetAdminSportDetailsAsync(
        SportId sportId,
        CancellationToken cancellationToken = default);
}
