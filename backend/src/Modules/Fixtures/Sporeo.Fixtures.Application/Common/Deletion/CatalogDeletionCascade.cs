using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Sports;

namespace Sporeo.Fixtures.Application.Common.Deletion;

/// <summary>
/// Soft-deletes catalog aggregates together with everything that belongs to them
/// (sport → leagues → seasons → fixtures) inside the current unit of work.
/// </summary>
/// <remarks>
/// Only non-deleted children are loaded, so running the cascade again for an already deleted parent is a no-op.
/// Nothing is saved here; the caller's commit persists the whole tree atomically.
/// </remarks>
internal sealed class CatalogDeletionCascade(
    ILeagueRepository leagueRepository,
    ISeasonRepository seasonRepository,
    IFixtureRepository fixtureRepository)
{
    /// <summary>
    /// Soft-deletes the sport, its leagues, their seasons and all fixtures of the sport.
    /// </summary>
    public async Task<Result> DeleteSportAsync(Sport sport, CancellationToken cancellationToken)
    {
        var sportResult = sport.Delete();
        if (sportResult.IsFailure)
            return sportResult;

        var leagues = await leagueRepository.GetBySportIdAsync(sport.Id, cancellationToken);
        var leaguesResult = await DeleteLeaguesAsync(leagues, cancellationToken);
        if (leaguesResult.IsFailure)
            return leaguesResult;

        // Fixtures may reference the sport directly without a league.
        var sportFixtures = await fixtureRepository.GetBySportIdAsync(sport.Id, cancellationToken);
        return DeleteFixtures(sportFixtures);
    }

    /// <summary>
    /// Soft-deletes the league, its seasons and all fixtures of the league or its seasons.
    /// </summary>
    public Task<Result> DeleteLeagueAsync(League league, CancellationToken cancellationToken) =>
        DeleteLeaguesAsync([league], cancellationToken);

    /// <summary>
    /// Soft-deletes the season and all of its fixtures.
    /// </summary>
    public async Task<Result> DeleteSeasonAsync(Season season, CancellationToken cancellationToken)
    {
        var seasonResult = season.Delete();
        if (seasonResult.IsFailure)
            return seasonResult;

        var fixtures = await fixtureRepository.GetBySeasonIdsAsync([season.Id], cancellationToken);
        return DeleteFixtures(fixtures);
    }

    private async Task<Result> DeleteLeaguesAsync(IReadOnlyList<League> leagues, CancellationToken cancellationToken)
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

        var leagueFixtures = await fixtureRepository.GetByLeagueIdsAsync(leagueIds, cancellationToken);
        var leagueFixturesResult = DeleteFixtures(leagueFixtures);
        if (leagueFixturesResult.IsFailure)
            return leagueFixturesResult;

        // Fixtures can point at a season of the league while carrying a different (or no) league id.
        var seasonIds = seasons.Select(season => season.Id).ToList();
        var seasonFixtures = await fixtureRepository.GetBySeasonIdsAsync(seasonIds, cancellationToken);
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
