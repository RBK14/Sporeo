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
        var metadata = request.Metadata;

        var fixtureResult = await fixtureLock.LockWithVenuesAndLoadAsync(
            request.FixtureId,
            metadata.VenueId,
            cancellationToken);
        if (fixtureResult.IsFailure)
            return fixtureResult;

        var fixture = fixtureResult.Value;

        // The venue is another aggregate, so its existence is checked here; only a changed venue needs checking.
        if (metadata.VenueId is not null && metadata.VenueId != fixture.VenueId)
        {
            var venue = await venueRepository.GetByIdIncludingDeletedAsync(metadata.VenueId, cancellationToken);
            if (venue is null)
                return Result.Failure(Errors.Venue.NotFound(metadata.VenueId));

            if (venue.IsDeleted)
                return Result.Failure(Errors.Venue.Deleted);
        }

        return fixture.CorrectManually(metadata.Name, metadata.StartDate, metadata.VenueId);
    }
}
