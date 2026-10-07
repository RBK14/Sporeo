using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueCoordinates;

internal sealed class UpdateVenueCoordinatesCommandHandler(
    IVenueRepository venueRepository,
    ICatalogLock catalogLock)
    : ICommandHandler<UpdateVenueCoordinatesCommand>
{
    public async Task<Result> Handle(UpdateVenueCoordinatesCommand request, CancellationToken cancellationToken)
    {
        var location = request.Location;

        var coordinatesResult = Coordinates.Create(location.Latitude, location.Longitude);
        if (coordinatesResult.IsFailure)
            return coordinatesResult;

        Address? address = null;
        if (!string.IsNullOrWhiteSpace(location.Country))
        {
            var addressResult = Address.Create(location.Street, location.City, location.Country);
            if (addressResult.IsFailure)
                return addressResult;

            address = addressResult.Value;
        }

        // Locked before loading, so a synchronization or geocoding committed meanwhile is seen and then kept out.
        var lockResult = await catalogLock.AcquireVenuesAsync([request.VenueId], LockPurpose.AdminCommand, cancellationToken);
        if (lockResult.IsFailure)
            return lockResult;

        var venue = await venueRepository.GetByIdIncludingDeletedAsync(request.VenueId, cancellationToken);
        if (venue is null)
            return Result.Failure(Errors.Venue.NotFound(request.VenueId));

        return venue.UpdateManually(venue.Name, address, coordinatesResult.Value);
    }
}
