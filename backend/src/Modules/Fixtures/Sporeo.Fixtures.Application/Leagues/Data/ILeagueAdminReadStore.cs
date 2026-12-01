// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagueDetails;
using Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagues;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;

namespace Sporeo.Fixtures.Application.Leagues.Data;

/// <summary>
/// Read-model port for administrative league queries. Unlike <see cref="ILeagueReadStore"/>, it can expose soft-deleted records.
/// </summary>
public interface ILeagueAdminReadStore
{
    /// <summary>
    /// Queries a paged league list for administrators, ordered by sport name, then league name.
    /// </summary>
    Task<PagedResult<AdminLeagueListItemReadModel>> GetAdminLeaguesAsync(
        AdminLeagueFilters filters,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the administrative view of a league with all its seasons, including soft-deleted leagues.
    /// </summary>
    Task<AdminLeagueDetailsReadModel?> GetAdminLeagueDetailsAsync(
        LeagueId leagueId,
        CancellationToken cancellationToken = default);
}
