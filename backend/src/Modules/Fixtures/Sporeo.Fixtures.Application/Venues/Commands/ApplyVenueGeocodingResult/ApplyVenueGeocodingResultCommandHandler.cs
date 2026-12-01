// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Venues.Commands.ApplyVenueGeocodingResult;

internal sealed class ApplyVenueGeocodingResultCommandHandler(
    IVenueRepository venueRepository,
    IAggregateLock aggregateLock)
    : ICommandHandler<ApplyVenueGeocodingResultCommand>
{
    public async Task<Result> Handle(ApplyVenueGeocodingResultCommand request, CancellationToken cancellationToken)
    {
        // Loaded fresh under the lock, so the venue decides against coordinates stored while geocoding was running.
        var lockResult = await aggregateLock.AcquireVenuesAsync([request.VenueId], LockPurpose.Synchronization, cancellationToken);
        if (lockResult.IsFailure)
            return lockResult;

        var venue = await venueRepository.GetByIdAsync(request.VenueId, cancellationToken);
        if (venue is null)
            return Result.Failure(Errors.Venue.NotFound(request.VenueId));

        if (request.Location is not null)
        {
            var coordinatesResult = Coordinates.Create(request.Location.Latitude, request.Location.Longitude);
            if (coordinatesResult.IsFailure)
                return coordinatesResult;

            // The Location service validates its address with the same rules, so this only converts the type.
            var addressResult = Address.CreateOptional(
                request.Location.Street,
                request.Location.City,
                request.Location.Country);
            if (addressResult.IsFailure)
                return addressResult;

            return venue.ApplyGeocodedLocation(addressResult.Value, coordinatesResult.Value);
        }

        if (request.Failure is not null)
            return venue.MarkGeocodingFailed(request.Failure.Status, request.Failure.ErrorCode);

        throw new InvalidOperationException("Either a location or a failure must be provided.");
    }
}
