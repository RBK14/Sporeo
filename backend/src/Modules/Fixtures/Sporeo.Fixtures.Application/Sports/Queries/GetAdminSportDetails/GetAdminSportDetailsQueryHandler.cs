// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Sports.Data;
using Sporeo.Fixtures.Domain.Common;

namespace Sporeo.Fixtures.Application.Sports.Queries.GetAdminSportDetails;

internal sealed class GetAdminSportDetailsQueryHandler(ISportAdminReadStore readStore)
    : IQueryHandler<GetAdminSportDetailsQuery, AdminSportDetailsReadModel>
{
    public async Task<Result<AdminSportDetailsReadModel>> Handle(
        GetAdminSportDetailsQuery request,
        CancellationToken cancellationToken)
    {
        var details = await readStore.GetAdminSportDetailsAsync(request.SportId, cancellationToken);
        return details is null
            ? Result.Failure<AdminSportDetailsReadModel>(Errors.Sport.NotFound(request.SportId))
            : Result.Success(details);
    }
}
