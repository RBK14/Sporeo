using MediatR;
using Microsoft.Extensions.Logging;
using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Venues.Abstractions;
using Sporeo.Fixtures.Application.Venues.Commands.ApplyVenueGeocodingResult;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Venues.Enums;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;
using Errors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Application.Venues.Commands.EnrichVenueLocation;

internal sealed class EnrichVenueLocationCommandHandler(
    IVenueRepository venueRepository,
    IGeocodingService geocodingService,
    ISender sender,
    ILogger<EnrichVenueLocationCommandHandler> logger) : ICommandHandler<EnrichVenueLocationCommand>
{
    public async Task<Result> Handle(EnrichVenueLocationCommand request, CancellationToken cancellationToken)
    {
        // Read without tracking: the slow, rate-limited geocoding call must not run under the venue lock,
        // and the result is applied to a venue loaded fresh under that lock.
        var input = await venueRepository.GetGeocodingInputAsync(request.VenueId, cancellationToken);

        if (input is null)
            return Result.Failure(DomainErrors.Venue.NotFound(request.VenueId));

        if (input.HasCoordinates)
            return Result.Success();

        var locationResult = await geocodingService.GetVenueLocationAsync(
            input.Name,
            input.Street,
            input.City,
            input.Country,
            cancellationToken);

        if (locationResult.IsSuccess)
        {
            return await sender.Send(
                new ApplyVenueGeocodingResultCommand(request.VenueId, locationResult.Value, Failure: null),
                cancellationToken);
        }

        logger.LogWarning(
            "Geocoding failed for venue {VenueId}. Reason: {Error}",
            request.VenueId,
            locationResult.Error);

        // Returning success commits the recorded failure so administrators can review the venue.
        var status = locationResult.Error.Code == Errors.Geocoding.NotFound.Code
            ? GeocodingStatus.NotFound
            : GeocodingStatus.Failed;

        return await sender.Send(
            new ApplyVenueGeocodingResultCommand(
                request.VenueId,
                Location: null,
                new GeocodingFailure(status, locationResult.Error.Code)),
            cancellationToken);
    }
}
