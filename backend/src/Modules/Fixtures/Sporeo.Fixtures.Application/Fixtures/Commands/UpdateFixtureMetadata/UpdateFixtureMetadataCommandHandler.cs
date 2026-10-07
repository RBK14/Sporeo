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

        // Sport and league stay as they are; moving a fixture between leagues is not an admin correction.
        var updateResult = fixture.UpdateManually(fixture.SportId, fixture.LeagueId, metadata.Name, metadata.StartDate);
        if (updateResult.IsFailure)
            return updateResult;

        if (metadata.VenueId == fixture.VenueId)
            return Result.Success();

        if (metadata.VenueId is null)
            return fixture.UnassignVenue();

        var venue = await venueRepository.GetByIdIncludingDeletedAsync(metadata.VenueId, cancellationToken);
        if (venue is null)
            return Result.Failure(Errors.Venue.NotFound(metadata.VenueId));

        if (venue.IsDeleted)
            return Result.Failure(Errors.Venue.Deleted);

        return fixture.AssignVenue(venue.Id);
    }
}
