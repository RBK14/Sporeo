using Microsoft.Extensions.Logging;
using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatch;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatchChunk;

/// <summary>
/// Upserts fixtures and venues for a single provider chunk inside one DI scope / DbContext.
/// </summary>
internal sealed class SyncFixturesBatchChunkCommandHandler(
    IFixtureRepository fixtureRepository,
    IVenueRepository venueRepository,
    ILeagueRepository leagueRepository,
    ISeasonRepository seasonRepository,
    IExternalProviderIdResolver idResolver,
    ICatalogLock catalogLock,
    ILogger<SyncFixturesBatchChunkCommandHandler> logger)
    : ICommandHandler<SyncFixturesBatchChunkCommand, SyncBatchResultDto>
{
    /// <inheritdoc />
    public async Task<Result<SyncBatchResultDto>> Handle(
        SyncFixturesBatchChunkCommand request,
        CancellationToken cancellationToken)
    {
        var lockResult = await catalogLock.AcquireLeaguesAsync([request.LeagueId], LockPurpose.Synchronization, cancellationToken);
        if (lockResult.IsFailure)
            return Result.Failure<SyncBatchResultDto>(lockResult.Error);

        // The league or its seasons may have been deleted after the batch started; re-check under the lock.
        var league = await leagueRepository.GetByIdAsync(request.LeagueId, cancellationToken);
        if (league is null)
        {
            logger.LogInformation(
                "Fixture chunk sync skipped {Count} fixtures: league {LeagueId} was deleted",
                request.Fixtures.Count,
                request.LeagueId.Value);

            return Result.Success(SyncBatchResultDto.Create(0, 0, skipped: request.Fixtures.Count, failed: 0));
        }

        var seasonMap = await GetActiveSeasonMapAsync(request, cancellationToken);
        var prepared = Prepare(request.ProviderName, request.Fixtures);
        var venues = prepared.Fixtures
            .Where(fixture => fixture.Venue is not null &&
                              !string.IsNullOrWhiteSpace(fixture.Venue.ProviderId))
            .Select(fixture => fixture.Venue!)
            .DistinctBy(venue => venue.ProviderId, StringComparer.Ordinal)
            .ToList();

        // Translate provider identifiers to internal ones; everything below works on internal ids.
        var resolvedVenues = await idResolver.ResolveVenuesAsync(
            request.ProviderName,
            venues.Select(venue => venue.ProviderId),
            cancellationToken);

        // Lock the venues before loading them for modification, so a venue deleted meanwhile is seen as deleted
        // (a tracked entity loaded earlier would keep its stale state). League before venues: the documented lock order.
        var venueIdsToLock = resolvedVenues.Values
            .Where(resolved => !resolved.IsDeleted)
            .Select(resolved => resolved.Id)
            .ToList();
        var venueLockResult = await catalogLock.AcquireVenuesAsync(venueIdsToLock, LockPurpose.Synchronization, cancellationToken);
        if (venueLockResult.IsFailure)
            return Result.Failure<SyncBatchResultDto>(venueLockResult.Error);

        var lockedVenues = (await venueRepository.GetByIdsAsync(venueIdsToLock, cancellationToken))
            .ToDictionary(venue => venue.Id);
        var existingVenues = MapByExternalId(resolvedVenues, lockedVenues);

        // A venue resolved as active but missing after the lock was deleted in between: treat it as deleted.
        var deletedVenueIds = resolvedVenues
            .Where(entry => entry.Value.IsDeleted || !lockedVenues.ContainsKey(entry.Value.Id))
            .Select(entry => entry.Key)
            .ToHashSet(StringComparer.Ordinal);

        var resolvedFixtures = await idResolver.ResolveFixturesAsync(
            request.ProviderName,
            prepared.Fixtures.Select(fixture => fixture.ProviderId),
            cancellationToken);

        var activeFixtureIds = resolvedFixtures.Values
            .Where(resolved => !resolved.IsDeleted)
            .Select(resolved => resolved.Id)
            .ToList();
        var loadedFixtures = (await fixtureRepository.GetByIdsAsync(activeFixtureIds, cancellationToken))
            .ToDictionary(fixture => fixture.Id);
        var existingFixtures = MapByExternalId(resolvedFixtures, loadedFixtures);

        var deletedFixtureIds = resolvedFixtures
            .Where(entry => entry.Value.IsDeleted || !loadedFixtures.ContainsKey(entry.Value.Id))
            .Select(entry => entry.Key)
            .ToHashSet(StringComparer.Ordinal);

        var venueIdMap = new Dictionary<string, VenueId>(StringComparer.Ordinal);
        new VenueBatchUpsert(venueRepository, logger).Process(
            request.ProviderName,
            venues,
            existingVenues,
            deletedVenueIds,
            venueIdMap);

        var fixtureReport = new FixtureBatchUpsert(fixtureRepository, logger).Process(
            request.SportId,
            request.LeagueId,
            seasonMap,
            request.ProviderName,
            prepared.Fixtures,
            existingFixtures,
            deletedFixtureIds,
            venueIdMap);

        var report = SyncBatchResultDto.Create(
            fixtureReport.Inserted,
            fixtureReport.Updated,
            fixtureReport.Skipped + prepared.DuplicateSkipped,
            fixtureReport.Failed + prepared.Failed);

        if (report.HasWarnings)
        {
            logger.LogWarning(
                "Fixture chunk sync completed with partial success. Inserted={Inserted}, Updated={Updated}, Skipped={Skipped}, Failed={Failed}",
                report.Inserted,
                report.Updated,
                report.Skipped,
                report.Failed);
        }
        else
        {
            logger.LogInformation(
                "Fixture chunk sync succeeded. Inserted={Inserted}, Updated={Updated}",
                report.Inserted,
                report.Updated);
        }

        return Result.Success(report);
    }

    private async Task<IReadOnlyDictionary<string, SeasonId>> GetActiveSeasonMapAsync(
        SyncFixturesBatchChunkCommand request,
        CancellationToken cancellationToken)
    {
        var activeSeasonIds = (await seasonRepository.GetByLeagueIdAsync(request.LeagueId, cancellationToken))
            .Select(season => season.Id)
            .ToHashSet();

        // Unmapped season names make the fixture upsert skip their fixtures.
        return request.SeasonMap
            .Where(entry => activeSeasonIds.Contains(entry.Value))
            .ToDictionary(entry => entry.Key, entry => entry.Value);
    }

    private static Dictionary<string, TEntity> MapByExternalId<TId, TEntity>(
        IReadOnlyDictionary<string, ResolvedId<TId>> resolved,
        IReadOnlyDictionary<TId, TEntity> loaded)
        where TId : notnull =>
        resolved
            .Where(entry => !entry.Value.IsDeleted && loaded.ContainsKey(entry.Value.Id))
            .ToDictionary(entry => entry.Key, entry => loaded[entry.Value.Id], StringComparer.Ordinal);

    private static PreparedFixtures Prepare(
        string providerName,
        IReadOnlyList<ExternalProviderFixtureDto> incoming)
    {
        var fixtures = new List<ExternalProviderFixtureDto>(incoming.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var duplicateSkipped = 0;
        var failed = 0;

        foreach (var fixture in incoming)
        {
            if (string.IsNullOrWhiteSpace(fixture.ProviderId) ||
                string.IsNullOrWhiteSpace(fixture.ProviderName) ||
                string.IsNullOrWhiteSpace(fixture.Name) ||
                !string.Equals(fixture.ProviderName, providerName, StringComparison.Ordinal) ||
                (fixture.Venue is not null &&
                 (!string.Equals(fixture.Venue.ProviderName, providerName, StringComparison.Ordinal) ||
                  string.IsNullOrWhiteSpace(fixture.Venue.ProviderId) ||
                  string.IsNullOrWhiteSpace(fixture.Venue.Name))))
            {
                failed++;
                continue;
            }

            if (!seen.Add(fixture.ProviderId))
            {
                duplicateSkipped++;
                continue;
            }

            fixtures.Add(fixture);
        }

        return new PreparedFixtures(fixtures, duplicateSkipped, failed);
    }

    private sealed record PreparedFixtures(
        IReadOnlyList<ExternalProviderFixtureDto> Fixtures,
        int DuplicateSkipped,
        int Failed);
}
