// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Common;

namespace Sporeo.Fixtures.Application.Venues.Queries.GetAdminVenueDetails;

internal sealed class GetAdminVenueDetailsQueryHandler(IVenueAdminReadStore readStore)
    : IQueryHandler<GetAdminVenueDetailsQuery, AdminVenueDetailsReadModel>
{
    public async Task<Result<AdminVenueDetailsReadModel>> Handle(
        GetAdminVenueDetailsQuery request,
        CancellationToken cancellationToken)
    {
        var venue = await readStore.GetAdminVenueDetailsAsync(request.VenueId, cancellationToken);
        return venue is null
            ? Result.Failure<AdminVenueDetailsReadModel>(Errors.Venue.NotFound(request.VenueId))
            : Result.Success(venue);
    }
}
