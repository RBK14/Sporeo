using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.BuildingBlocks.Domain.Time;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Common;

namespace Sporeo.Fixtures.Application.Venues.Commands.DeleteVenue;

internal sealed class DeleteVenueCommandHandler(
    IVenueRepository venueRepository,
    IFixtureRepository fixtureRepository)
    : ICommandHandler<DeleteVenueCommand>
{
    public async Task<Result> Handle(DeleteVenueCommand request, CancellationToken cancellationToken)
    {
        // Deleted venues are resolved too, so a repeated delete succeeds instead of returning not found.
        var venue = await venueRepository.GetByIdIncludingDeletedAsync(request.VenueId, cancellationToken);
        if (venue is null)
            return Result.Failure(Errors.Venue.NotFound(request.VenueId));

        var deleteResult = venue.Delete();
        if (deleteResult.IsFailure)
            return deleteResult;

        // Played and finished fixtures keep the venue for historical accuracy; postponed ones are unassigned.
        var upcomingFixtures = await fixtureRepository.GetUpcomingByVenueIdAsync(
            venue.Id,
            SystemTimeProvider.Now,
            cancellationToken);

        foreach (var fixture in upcomingFixtures)
        {
            var unassignResult = fixture.UnassignVenue();
            if (unassignResult.IsFailure)
                return unassignResult;
        }

        return Result.Success();
    }
}
