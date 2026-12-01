// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Fixtures.Data;

namespace Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtures;

internal sealed class GetAdminFixturesQueryHandler(IFixtureAdminReadStore readStore)
    : IQueryHandler<GetAdminFixturesQuery, PagedResult<AdminFixtureListItemReadModel>>
{
    public async Task<Result<PagedResult<AdminFixtureListItemReadModel>>> Handle(
        GetAdminFixturesQuery request,
        CancellationToken cancellationToken)
    {
        var result = await readStore.GetAdminFixturesAsync(request.Filters, request.Pagination, cancellationToken);
        return Result.Success(result);
    }
}
