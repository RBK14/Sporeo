// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueCoordinates;

internal sealed class UpdateVenueCoordinatesCommandHandler(
    IVenueRepository venueRepository,
    IAggregateLock aggregateLock)
    : ICommandHandler<UpdateVenueCoordinatesCommand>
{
    public async Task<Result> Handle(UpdateVenueCoordinatesCommand request, CancellationToken cancellationToken)
    {
        var coordinatesResult = Coordinates.Create(request.Latitude, request.Longitude);
        if (coordinatesResult.IsFailure)
            return coordinatesResult;

        var addressResult = Address.CreateOptional(request.Street, request.City, request.Country);
        if (addressResult.IsFailure)
            return addressResult;

        // Locked before loading, so a synchronization or geocoding committed meanwhile is seen and then kept out.
        var lockResult = await aggregateLock.AcquireVenuesAsync([request.VenueId], LockPurpose.AdminCommand, cancellationToken);
        if (lockResult.IsFailure)
            return lockResult;

        var venue = await venueRepository.GetByIdIncludingDeletedAsync(request.VenueId, cancellationToken);
        if (venue is null)
            return Result.Failure(Errors.Venue.NotFound(request.VenueId));

        return venue.SetLocationManually(addressResult.Value, coordinatesResult.Value);
    }
}
