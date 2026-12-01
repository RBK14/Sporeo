// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Application.Pagination;

namespace Sporeo.Fixtures.Application.Sports.Queries.GetAdminSports;

/// <summary>
/// Query that retrieves a paginated list of all sports for the administration panel.
/// </summary>
/// <param name="Pagination">Paging parameters for the result set.</param>
/// <param name="Filters">Optional filters applied to the sport list.</param>
public sealed record GetAdminSportsQuery(
    PaginationParams Pagination,
    AdminSportFilters Filters) : IQuery<PagedResult<AdminSportListItemReadModel>>;
