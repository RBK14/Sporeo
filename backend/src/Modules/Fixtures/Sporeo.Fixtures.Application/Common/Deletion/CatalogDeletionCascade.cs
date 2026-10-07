using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Application.Common.Deletion;

/// <summary>
/// Soft-deletes catalog aggregates together with everything that belongs to them
/// (sport → leagues → seasons → fixtures) inside the current unit of work.
/// </summary>
/// <remarks>
/// Only non-deleted children are loaded, so running the cascade again for an already deleted parent is a no-op.
/// Nothing is saved here; the caller's commit persists the whole tree atomically.
/// The affected sport and leagues are locked before their children are read, so a running fixture synchronization
/// or catalog update cannot attach new data to an entry that is being deleted. Callers must run as a transactional command.
/// </remarks>
internal sealed class CatalogDeletionCascade(
    ILeagueRepository leagueRepository,
    ISeasonRepository seasonRepository,
    IFixtureRepository fixtureRepository,
    ICatalogLock catalogLock)
{
    /// <summary>
    /// Soft-deletes the sport, its leagues, their seasons and all fixtures of the sport.
    /// </summary>
    public async Task<Result> DeleteSportAsync(Sport sport, CancellationToken cancellationToken)
    {
        // Sport before leagues: the documented lock order that keeps callers deadlock-free.
        var sportLockResult = await catalogLock.AcquireSportsAsync([sport.Id], LockPurpose.AdminCommand, cancellationToken);
        if (sportLockResult.IsFailure)
            return sportLockResult;

        var leagues = await leagueRepository.GetBySportIdAsync(sport.Id, cancellationToken);
        var lockResult = await catalogLock.AcquireLeaguesAsync(
            leagues.Select(league => league.Id),
            LockPurpose.AdminCommand,
            cancellationToken);
        if (lockResult.IsFailure)
            return lockResult;

        var sportResult = sport.Delete();
        if (sportResult.IsFailure)
            return sportResult;

        // Fixtures may reference the sport directly without a league; they are all covered by one lookup,
        // so the league and season lookups only need fixtures that point at another sport.
        var sportFixtures = await fixtureRepository.GetBySportIdAsync(sport.Id, cancellationToken);
        var sportFixturesResult = DeleteFixtures(sportFixtures);
        if (sportFixturesResult.IsFailure)
            return sportFixturesResult;

        return await DeleteLeaguesAsync(leagues, sport.Id, cancellationToken);
    }

    /// <summary>
    /// Soft-deletes the league, its seasons and all fixtures of the league or its seasons.
    /// </summary>
    public async Task<Result> DeleteLeagueAsync(League league, CancellationToken cancellationToken)
    {
        var lockResult = await catalogLock.AcquireLeaguesAsync([league.Id], LockPurpose.AdminCommand, cancellationToken);
        if (lockResult.IsFailure)
            return lockResult;

        return await DeleteLeaguesAsync([league], excludingSportId: null, cancellationToken);
    }

    /// <summary>
    /// Soft-deletes the season and all of its fixtures.
    /// </summary>
    public async Task<Result> DeleteSeasonAsync(Season season, CancellationToken cancellationToken)
    {
        var lockResult = await catalogLock.AcquireLeaguesAsync([season.LeagueId], LockPurpose.AdminCommand, cancellationToken);
        if (lockResult.IsFailure)
            return lockResult;

        var seasonResult = season.Delete();
        if (seasonResult.IsFailure)
            return seasonResult;

        var fixtures = await fixtureRepository.GetBySeasonIdsAsync([season.Id], cancellationToken: cancellationToken);
        return DeleteFixtures(fixtures);
    }

    private async Task<Result> DeleteLeaguesAsync(
        IReadOnlyList<League> leagues,
        SportId? excludingSportId,
        CancellationToken cancellationToken)
    {
        if (leagues.Count == 0)
            return Result.Success();

        foreach (var league in leagues)
        {
            var leagueResult = league.Delete();
            if (leagueResult.IsFailure)
                return leagueResult;
        }

        var leagueIds = leagues.Select(league => league.Id).ToList();
        var seasons = await seasonRepository.GetByLeagueIdsAsync(leagueIds, cancellationToken);
        foreach (var season in seasons)
        {
            var seasonResult = season.Delete();
            if (seasonResult.IsFailure)
                return seasonResult;
        }

        var leagueFixtures = await fixtureRepository.GetByLeagueIdsAsync(leagueIds, excludingSportId, cancellationToken);
        var leagueFixturesResult = DeleteFixtures(leagueFixtures);
        if (leagueFixturesResult.IsFailure)
            return leagueFixturesResult;

        // Fixtures can point at a season of the league while carrying a different (or no) league id.
        var seasonIds = seasons.Select(season => season.Id).ToList();
        var seasonFixtures = await fixtureRepository.GetBySeasonIdsAsync(seasonIds, excludingSportId, cancellationToken);
        return DeleteFixtures(seasonFixtures);
    }

    private static Result DeleteFixtures(IEnumerable<Fixture> fixtures)
    {
        foreach (var fixture in fixtures)
        {
            var fixtureResult = fixture.Delete();
            if (fixtureResult.IsFailure)
                return fixtureResult;
        }

        return Result.Success();
    }
}
