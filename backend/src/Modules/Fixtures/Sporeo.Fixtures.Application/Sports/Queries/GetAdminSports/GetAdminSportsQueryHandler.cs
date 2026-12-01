// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Sports.Data;

namespace Sporeo.Fixtures.Application.Sports.Queries.GetAdminSports;

internal sealed class GetAdminSportsQueryHandler(ISportAdminReadStore readStore)
    : IQueryHandler<GetAdminSportsQuery, PagedResult<AdminSportListItemReadModel>>
{
    public async Task<Result<PagedResult<AdminSportListItemReadModel>>> Handle(
        GetAdminSportsQuery request,
        CancellationToken cancellationToken)
    {
        var result = await readStore.GetAdminSportsAsync(request.Filters, request.Pagination, cancellationToken);
        return Result.Success(result);
    }
}
