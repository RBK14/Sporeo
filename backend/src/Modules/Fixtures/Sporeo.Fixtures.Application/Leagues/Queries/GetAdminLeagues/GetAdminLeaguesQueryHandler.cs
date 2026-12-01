// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Leagues.Data;

namespace Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagues;

internal sealed class GetAdminLeaguesQueryHandler(ILeagueAdminReadStore readStore)
    : IQueryHandler<GetAdminLeaguesQuery, PagedResult<AdminLeagueListItemReadModel>>
{
    public async Task<Result<PagedResult<AdminLeagueListItemReadModel>>> Handle(
        GetAdminLeaguesQuery request,
        CancellationToken cancellationToken)
    {
        var result = await readStore.GetAdminLeaguesAsync(request.Filters, request.Pagination, cancellationToken);
        return Result.Success(result);
    }
}
