// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Domain.Common;

namespace Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtureDetails;

internal sealed class GetAdminFixtureDetailsQueryHandler(IFixtureAdminReadStore readStore)
    : IQueryHandler<GetAdminFixtureDetailsQuery, AdminFixtureDetailsReadModel>
{
    public async Task<Result<AdminFixtureDetailsReadModel>> Handle(
        GetAdminFixtureDetailsQuery request,
        CancellationToken cancellationToken)
    {
        var details = await readStore.GetAdminFixtureDetailsAsync(request.FixtureId, cancellationToken);
        return details is null
            ? Result.Failure<AdminFixtureDetailsReadModel>(Errors.Fixture.NotFound(request.FixtureId))
            : Result.Success(details);
    }
}
