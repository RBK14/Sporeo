// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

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
        var addressResult = Address.CreateOptional(request.Street, request.City, request.Country);
        if (addressResult.IsFailure)
            return Result.Failure<VenueId>(addressResult.Error);

        Coordinates? coordinates = null;
        if (request.Latitude is { } latitude && request.Longitude is { } longitude)
        {
            var coordinatesResult = Coordinates.Create(latitude, longitude);
            if (coordinatesResult.IsFailure)
                return Result.Failure<VenueId>(coordinatesResult.Error);

            coordinates = coordinatesResult.Value;
        }

        // Without coordinates the venue raises VenueGeocodingRequestedDomainEvent, which geocodes it in the background.
        var venueResult = Venue.CreateManually(request.Name, addressResult.Value, coordinates);
        if (venueResult.IsFailure)
            return Result.Failure<VenueId>(venueResult.Error);

        var venue = venueResult.Value;
        venueRepository.Add(venue);

        return Result.Success(venue.Id);
    }
}
