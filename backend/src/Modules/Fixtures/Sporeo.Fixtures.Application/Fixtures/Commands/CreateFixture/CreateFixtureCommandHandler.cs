using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Application.Sports.Data;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.CreateFixture;

internal sealed class CreateFixtureCommandHandler(
    ICatalogLock catalogLock,
    ISportRepository sportRepository,
    ILeagueRepository leagueRepository,
    ISeasonRepository seasonRepository,
    IVenueRepository venueRepository,
    IFixtureRepository fixtureRepository)
    : ICommandHandler<CreateFixtureCommand, FixtureId>
{
    public async Task<Result<FixtureId>> Handle(CreateFixtureCommand request, CancellationToken cancellationToken)
    {
        var lockResult = await LockParentsAsync(request, cancellationToken);
        if (lockResult.IsFailure)
            return Result.Failure<FixtureId>(lockResult.Error);

        var parentsResult = await EnsureParentsAsync(request, cancellationToken);
        if (parentsResult.IsFailure)
            return Result.Failure<FixtureId>(parentsResult.Error);

        var fixtureResult = Fixture.CreateManually(
            request.SportId,
            request.LeagueId,
            request.SeasonId,
            request.Name,
            request.StartDate);
        if (fixtureResult.IsFailure)
            return Result.Failure<FixtureId>(fixtureResult.Error);

        var fixture = fixtureResult.Value;

        if (request.VenueId is not null)
        {
            var assignResult = fixture.AssignVenue(request.VenueId);
            if (assignResult.IsFailure)
                return Result.Failure<FixtureId>(assignResult.Error);
        }

        fixtureRepository.Add(fixture);

        return Result.Success(fixture.Id);
    }

    // Deleting a sport, league or venue cascades to its fixtures under the same locks, so holding them keeps the new
    // fixture from being added to a parent that is being deleted. Acquired in the documented order: sports, leagues, venues.
    private async Task<Result> LockParentsAsync(CreateFixtureCommand request, CancellationToken cancellationToken)
    {
        var sportLockResult = await catalogLock.AcquireSportsAsync(
            [request.SportId],
            LockPurpose.AdminCommand,
            cancellationToken);
        if (sportLockResult.IsFailure)
            return sportLockResult;

        if (request.LeagueId is not null)
        {
            var leagueLockResult = await catalogLock.AcquireLeaguesAsync(
                [request.LeagueId],
                LockPurpose.AdminCommand,
                cancellationToken);
            if (leagueLockResult.IsFailure)
                return leagueLockResult;
        }

        if (request.VenueId is not null)
        {
            var venueLockResult = await catalogLock.AcquireVenuesAsync(
                [request.VenueId],
                LockPurpose.AdminCommand,
                cancellationToken);
            if (venueLockResult.IsFailure)
                return venueLockResult;
        }

        return Result.Success();
    }

    // The parents are other aggregates, so their existence and the sport → league → season hierarchy are checked here.
    // Deleted parents are resolved too, so they are reported as deleted (conflict) rather than not found.
    private async Task<Result> EnsureParentsAsync(CreateFixtureCommand request, CancellationToken cancellationToken)
    {
        var sport = await sportRepository.GetByIdIncludingDeletedAsync(request.SportId, cancellationToken);
        if (sport is null)
            return Result.Failure(Errors.Sport.NotFound(request.SportId));

        if (sport.IsDeleted)
            return Result.Failure(Errors.Sport.Deleted);

        if (request.LeagueId is not null)
        {
            var league = await leagueRepository.GetByIdIncludingDeletedAsync(request.LeagueId, cancellationToken);
            if (league is null)
                return Result.Failure(Errors.League.NotFound(request.LeagueId));

            if (league.IsDeleted)
                return Result.Failure(Errors.League.Deleted);

            if (league.SportId != request.SportId)
                return Result.Failure(Errors.League.InconsistentHierarchy);
        }

        if (request.SeasonId is not null)
        {
            var season = await seasonRepository.GetByIdIncludingDeletedAsync(request.SeasonId, cancellationToken);
            if (season is null)
                return Result.Failure(Errors.Season.NotFound(request.SeasonId));

            if (season.IsDeleted)
                return Result.Failure(Errors.Season.Deleted);

            if (season.LeagueId != request.LeagueId)
                return Result.Failure(Errors.Season.InconsistentHierarchy);
        }

        if (request.VenueId is not null)
        {
            var venue = await venueRepository.GetByIdIncludingDeletedAsync(request.VenueId, cancellationToken);
            if (venue is null)
                return Result.Failure(Errors.Venue.NotFound(request.VenueId));

            if (venue.IsDeleted)
                return Result.Failure(Errors.Venue.Deleted);
        }

        return Result.Success();
    }
}
