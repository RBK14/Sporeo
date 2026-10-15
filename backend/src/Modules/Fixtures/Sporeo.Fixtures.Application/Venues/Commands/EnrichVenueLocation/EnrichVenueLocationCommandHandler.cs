using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Venues.Commands.ApplyVenueGeocodingResult;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Venues.Enums;
using Sporeo.Location.Core.Geocoding.Abstractions;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;
using LocationErrors = Sporeo.Location.Core.Common.Errors;

namespace Sporeo.Fixtures.Application.Venues.Commands.EnrichVenueLocation;

internal sealed class EnrichVenueLocationCommandHandler(
    IVenueRepository venueRepository,
    IGeocodingService geocodingService,
    IServiceScopeFactory scopeFactory,
    ILogger<EnrichVenueLocationCommandHandler> logger) : ICommandHandler<EnrichVenueLocationCommand>
{
    public async Task<Result> Handle(EnrichVenueLocationCommand request, CancellationToken cancellationToken)
    {
        // Read without tracking: the slow, rate-limited geocoding call must not run under the venue lock,
        // and the result is applied to a venue loaded fresh under that lock.
        var input = await venueRepository.GetGeocodingInputAsync(request.VenueId, cancellationToken);

        if (input is null)
            return Result.Failure(DomainErrors.Venue.NotFound(request.VenueId));

        // Skipping here only saves the geocoding call; the venue itself refuses to overwrite its coordinates.
        if (input.HasCoordinates)
            return Result.Success();

        var locationResult = await geocodingService.GetVenueLocationAsync(
            input.Name,
            input.Street,
            input.City,
            input.Country,
            request.IgnoreCachedMiss,
            cancellationToken);

        if (locationResult.IsSuccess)
        {
            return await ApplyAsync(
                new ApplyVenueGeocodingResultCommand(request.VenueId, locationResult.Value, Failure: null),
                cancellationToken);
        }

        logger.LogWarning(
            "Geocoding failed for venue {VenueId}. Reason: {Error}",
            request.VenueId,
            locationResult.Error);

        // Returning success commits the recorded failure so administrators can review the venue.
        var status = locationResult.Error.Code == LocationErrors.Geocoding.NotFound.Code
            ? GeocodingStatus.NotFound
            : GeocodingStatus.Failed;

        return await ApplyAsync(
            new ApplyVenueGeocodingResultCommand(
                request.VenueId,
                Location: null,
                new GeocodingFailure(status, locationResult.Error.Code)),
            cancellationToken);
    }

    // The result is stored in its own scope and transaction: this command often runs inside the outbox processor,
    // whose tracked messages must not be cleared when the transaction's execution strategy retries.
    private async Task<Result> ApplyAsync(ApplyVenueGeocodingResultCommand command, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        return await sender.Send(command, cancellationToken);
    }
}
