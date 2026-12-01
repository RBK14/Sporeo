// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Application.Pagination;

namespace Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagues;

/// <summary>
/// Query that retrieves a paginated list of all leagues for the administration panel.
/// </summary>
/// <param name="Pagination">Paging parameters for the result set.</param>
/// <param name="Filters">Optional filters applied to the league list.</param>
public sealed record GetAdminLeaguesQuery(
    PaginationParams Pagination,
    AdminLeagueFilters Filters) : IQuery<PagedResult<AdminLeagueListItemReadModel>>;
