using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Venues.Commands.CreateVenue;

internal sealed class CreateVenueCommandHandler(IVenueRepository venueRepository)
    : ICommandHandler<CreateVenueCommand, VenueId>
{
    public async Task<Result<VenueId>> Handle(CreateVenueCommand request, CancellationToken cancellationToken)
    {
        Address? address = null;
        if (!string.IsNullOrWhiteSpace(request.Country))
        {
            var addressResult = Address.Create(request.Street, request.City, request.Country);
            if (addressResult.IsFailure)
                return Result.Failure<VenueId>(addressResult.Error);

            address = addressResult.Value;
        }

        Coordinates? coordinates = null;
        if (request.Latitude is { } latitude && request.Longitude is { } longitude)
        {
            var coordinatesResult = Coordinates.Create(latitude, longitude);
            if (coordinatesResult.IsFailure)
                return Result.Failure<VenueId>(coordinatesResult.Error);

            coordinates = coordinatesResult.Value;
        }

        // Without coordinates the venue raises VenueGeocodingRequestedDomainEvent, which geocodes it in the background.
        var venueResult = Venue.CreateManually(request.Name, address, coordinates);
        if (venueResult.IsFailure)
            return Result.Failure<VenueId>(venueResult.Error);

        var venue = venueResult.Value;
        venueRepository.Add(venue);

        return Result.Success(venue.Id);
    }
}
