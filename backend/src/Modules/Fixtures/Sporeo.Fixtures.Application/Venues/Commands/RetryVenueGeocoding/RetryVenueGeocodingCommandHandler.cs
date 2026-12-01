// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Venues.Data;

namespace Sporeo.Fixtures.Application.Venues.Commands.RetryVenueGeocoding;

internal sealed class RetryVenueGeocodingCommandHandler(
    IVenueRepository venueRepository,
    IAggregateLock aggregateLock)
    : ICommandHandler<RetryVenueGeocodingCommand, RetryVenueGeocodingResultDto>
{
    public async Task<Result<RetryVenueGeocodingResultDto>> Handle(
        RetryVenueGeocodingCommand request,
        CancellationToken cancellationToken)
    {
        var venueIds = request.VenueIds.Distinct().ToList();

        // Locked before loading, so coordinates committed meanwhile by an admin or the geocoder are seen.
        var lockResult = await aggregateLock.AcquireVenuesAsync(venueIds, LockPurpose.AdminCommand, cancellationToken);
        if (lockResult.IsFailure)
            return Result.Failure<RetryVenueGeocodingResultDto>(lockResult.Error);

        // Deleted venues are not returned, so they count as skipped like unknown ones.
        var venues = await venueRepository.GetByIdsAsync(venueIds, cancellationToken);

        var queued = 0;
        foreach (var venue in venues)
        {
            var retryResult = venue.RequestGeocodingRetry();
            if (retryResult.IsFailure)
                return Result.Failure<RetryVenueGeocodingResultDto>(retryResult.Error);

            if (retryResult.Value)
                queued++;
        }

        return new RetryVenueGeocodingResultDto(queued, venueIds.Count - queued);
    }
}
