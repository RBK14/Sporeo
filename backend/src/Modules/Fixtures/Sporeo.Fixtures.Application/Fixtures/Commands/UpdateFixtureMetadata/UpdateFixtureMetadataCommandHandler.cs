// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Fixtures.Common;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Common;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.UpdateFixtureMetadata;

internal sealed class UpdateFixtureMetadataCommandHandler(
    FixtureLock fixtureLock,
    IVenueRepository venueRepository)
    : ICommandHandler<UpdateFixtureMetadataCommand>
{
    public async Task<Result> Handle(UpdateFixtureMetadataCommand request, CancellationToken cancellationToken)
    {
        var fixtureResult = await fixtureLock.LockWithVenuesAndLoadAsync(
            request.FixtureId,
            request.VenueId,
            cancellationToken);
        if (fixtureResult.IsFailure)
            return fixtureResult;

        var fixture = fixtureResult.Value;

        // The venue is another aggregate, so its existence is checked here; only a changed venue needs checking.
        if (request.VenueId is not null && request.VenueId != fixture.VenueId)
        {
            var venue = await venueRepository.GetByIdIncludingDeletedAsync(request.VenueId, cancellationToken);
            if (venue is null)
                return Result.Failure(Errors.Venue.NotFound(request.VenueId));

            if (venue.IsDeleted)
                return Result.Failure(Errors.Venue.Deleted);
        }

        return fixture.CorrectManually(request.Name, request.StartDate, request.VenueId);
    }
}
