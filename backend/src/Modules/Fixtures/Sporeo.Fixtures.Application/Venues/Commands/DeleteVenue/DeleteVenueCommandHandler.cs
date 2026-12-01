// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.BuildingBlocks.Domain.Time;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Common;

namespace Sporeo.Fixtures.Application.Venues.Commands.DeleteVenue;

internal sealed class DeleteVenueCommandHandler(
    IVenueRepository venueRepository,
    IFixtureRepository fixtureRepository,
    IAggregateLock aggregateLock)
    : ICommandHandler<DeleteVenueCommand>
{
    public async Task<Result> Handle(DeleteVenueCommand request, CancellationToken cancellationToken)
    {
        // Deleted venues are resolved too, so a repeated delete succeeds instead of returning not found.
        var venue = await venueRepository.GetByIdIncludingDeletedAsync(request.VenueId, cancellationToken);
        if (venue is null)
            return Result.Failure(Errors.Venue.NotFound(request.VenueId));

        // Keeps a running synchronization from assigning the venue to fixtures while it is being deleted.
        var lockResult = await aggregateLock.AcquireVenuesAsync([venue.Id], LockPurpose.AdminCommand, cancellationToken);
        if (lockResult.IsFailure)
            return lockResult;

        venue.Delete();

        // The query only narrows the candidates; each fixture decides whether it keeps the venue for historical accuracy.
        var now = SystemTimeProvider.Now;
        var upcomingFixtures = await fixtureRepository.GetUpcomingByVenueIdAsync(venue.Id, now, cancellationToken);

        foreach (var fixture in upcomingFixtures)
            fixture.ReleaseDeletedVenue(venue.Id, now);

        return Result.Success();
    }
}
