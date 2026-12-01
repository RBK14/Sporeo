// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Fixtures.Queries.Common;

namespace Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtures;

/// <summary>
/// Query that searches fixtures for the administration panel, optionally including soft-deleted records.
/// </summary>
/// <param name="Pagination">Paging parameters for the result set.</param>
/// <param name="Filters">Optional filters applied to the fixture search.</param>
public sealed record GetAdminFixturesQuery(
    PaginationParams Pagination,
    AdminFixtureFilters Filters) : IQuery<PagedResult<AdminFixtureListItemReadModel>>;
