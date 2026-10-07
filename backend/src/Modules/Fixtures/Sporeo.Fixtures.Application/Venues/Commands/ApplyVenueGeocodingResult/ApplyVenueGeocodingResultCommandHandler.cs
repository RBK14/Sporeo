using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Common;

namespace Sporeo.Fixtures.Application.Venues.Commands.ApplyVenueGeocodingResult;

internal sealed class ApplyVenueGeocodingResultCommandHandler(
    IVenueRepository venueRepository,
    ICatalogLock catalogLock)
    : ICommandHandler<ApplyVenueGeocodingResultCommand>
{
    public async Task<Result> Handle(ApplyVenueGeocodingResultCommand request, CancellationToken cancellationToken)
    {
        var lockResult = await catalogLock.AcquireVenuesAsync([request.VenueId], LockPurpose.Synchronization, cancellationToken);
        if (lockResult.IsFailure)
            return lockResult;

        var venue = await venueRepository.GetByIdAsync(request.VenueId, cancellationToken);
        if (venue is null)
            return Result.Failure(Errors.Venue.NotFound(request.VenueId));

        // Coordinates stored while the geocoding call was running (manually or by synchronization) take precedence.
        if (venue.Coordinates is not null)
            return Result.Success();

        if (request.Location is not null)
            return venue.ApplyGeocodedLocation(request.Location.Address, request.Location.Coordinates);

        if (request.Failure is not null)
            return venue.MarkGeocodingFailed(request.Failure.Status, request.Failure.ErrorCode);

        throw new InvalidOperationException("Either a location or a failure must be provided.");
    }
}
