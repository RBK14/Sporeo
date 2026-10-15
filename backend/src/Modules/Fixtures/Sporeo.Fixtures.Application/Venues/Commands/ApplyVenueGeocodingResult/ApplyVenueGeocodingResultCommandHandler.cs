using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using GeocodedLocation = Sporeo.Location.Core.Model.GeocodedLocation;

namespace Sporeo.Fixtures.Application.Venues.Commands.ApplyVenueGeocodingResult;

internal sealed class ApplyVenueGeocodingResultCommandHandler(
    IVenueRepository venueRepository,
    ICatalogLock catalogLock)
    : ICommandHandler<ApplyVenueGeocodingResultCommand>
{
    public async Task<Result> Handle(ApplyVenueGeocodingResultCommand request, CancellationToken cancellationToken)
    {
        // Loaded fresh under the lock, so the venue decides against coordinates stored while geocoding was running.
        var lockResult = await catalogLock.AcquireVenuesAsync([request.VenueId], LockPurpose.Synchronization, cancellationToken);
        if (lockResult.IsFailure)
            return lockResult;

        var venue = await venueRepository.GetByIdAsync(request.VenueId, cancellationToken);
        if (venue is null)
            return Result.Failure(Errors.Venue.NotFound(request.VenueId));

        if (request.Location is not null)
        {
            var coordinatesResult = Coordinates.Create(
                request.Location.Coordinates.Latitude,
                request.Location.Coordinates.Longitude);
            if (coordinatesResult.IsFailure)
                return coordinatesResult;

            var addressResult = ToVenueAddress(request.Location);
            if (addressResult.IsFailure)
                return addressResult;

            return venue.ApplyGeocodedLocation(addressResult.Value, coordinatesResult.Value);
        }

        if (request.Failure is not null)
            return venue.MarkGeocodingFailed(request.Failure.Status, request.Failure.ErrorCode);

        throw new InvalidOperationException("Either a location or a failure must be provided.");
    }

    // The Location service validates its address with the same rules, so this only converts the type.
    private static Result<Address?> ToVenueAddress(GeocodedLocation location)
    {
        if (location.Address is null)
            return Result.Success<Address?>(null);

        var addressResult = Address.Create(location.Address.Street, location.Address.City, location.Address.Country);

        return addressResult.IsSuccess
            ? Result.Success<Address?>(addressResult.Value)
            : Result.Failure<Address?>(addressResult.Error);
    }
}
