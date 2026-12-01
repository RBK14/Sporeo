// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Common;

namespace Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueMetadata;

internal sealed class UpdateVenueMetadataCommandHandler(
    IVenueRepository venueRepository,
    IAggregateLock aggregateLock)
    : ICommandHandler<UpdateVenueMetadataCommand>
{
    public async Task<Result> Handle(UpdateVenueMetadataCommand request, CancellationToken cancellationToken)
    {
        // Locked before loading, so a synchronization committed meanwhile is seen and then kept out.
        var lockResult = await aggregateLock.AcquireVenuesAsync([request.VenueId], LockPurpose.AdminCommand, cancellationToken);
        if (lockResult.IsFailure)
            return lockResult;

        var venue = await venueRepository.GetByIdIncludingDeletedAsync(request.VenueId, cancellationToken);
        if (venue is null)
            return Result.Failure(Errors.Venue.NotFound(request.VenueId));

        return venue.UpdateManually(request.Name);
    }
}
