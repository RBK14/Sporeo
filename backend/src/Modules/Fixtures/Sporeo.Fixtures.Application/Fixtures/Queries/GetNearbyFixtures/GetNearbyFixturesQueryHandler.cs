// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Fixtures.Data;

namespace Sporeo.Fixtures.Application.Fixtures.Queries.GetNearbyFixtures;

internal sealed class GetNearbyFixturesQueryHandler(IFixtureReadStore readStore)
    : IQueryHandler<GetNearbyFixturesQuery, IReadOnlyList<NearbyFixtureListItemReadModel>>
{
    public async Task<Result<IReadOnlyList<NearbyFixtureListItemReadModel>>> Handle(
        GetNearbyFixturesQuery request,
        CancellationToken cancellationToken)
    {
        var result = await readStore.GetNearbyFixturesAsync(
            request.Latitude,
            request.Longitude,
            request.RadiusInMeters,
            request.Filters,
            GetNearbyFixturesQuery.MaxResults,
            cancellationToken);

        return Result.Success(result);
    }
}
