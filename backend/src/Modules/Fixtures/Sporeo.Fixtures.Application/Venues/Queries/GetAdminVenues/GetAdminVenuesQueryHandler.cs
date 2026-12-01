// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Venues.Data;

namespace Sporeo.Fixtures.Application.Venues.Queries.GetAdminVenues;

internal sealed class GetAdminVenuesQueryHandler(IVenueAdminReadStore readStore)
    : IQueryHandler<GetAdminVenuesQuery, PagedResult<AdminVenueListItemReadModel>>
{
    public async Task<Result<PagedResult<AdminVenueListItemReadModel>>> Handle(
        GetAdminVenuesQuery request,
        CancellationToken cancellationToken)
    {
        var result = await readStore.GetAdminVenuesAsync(request.Filters, request.Pagination, cancellationToken);
        return Result.Success(result);
    }
}
