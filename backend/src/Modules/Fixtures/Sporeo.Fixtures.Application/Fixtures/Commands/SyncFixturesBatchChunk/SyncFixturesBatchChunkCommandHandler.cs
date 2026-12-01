// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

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
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;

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
    IAggregateLock aggregateLock,
    ILogger<SyncFixturesBatchChunkCommandHandler> logger)
    : ICommandHandler<SyncFixturesBatchChunkCommand, SyncBatchResultDto>
{
    /// <inheritdoc />
    public async Task<Result<SyncBatchResultDto>> Handle(
        SyncFixturesBatchChunkCommand request,
        CancellationToken cancellationToken)
    {
        var lockResult = await aggregateLock.AcquireLeaguesAsync([request.LeagueId], LockPurpose.Synchronization, cancellationToken);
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
        var prepared = Prepare(request.ProviderKey, request.Fixtures);

        // Decide which provider id each venue is synchronized under (real, matched by name, or fallback key);
        // everything below works on these effective ids only.
        var venueResolution = await new VenueIdentityResolver(idResolver, logger).ResolveAsync(
            request.ProviderKey,
            prepared.Fixtures.Select(fixture => fixture.Venue).OfType<ExternalProviderFixtureVenueDto>().ToList(),
            cancellationToken);
        var fixtures = prepared.Fixtures.Select(venueResolution.Rewrite).ToList();

        // Lock the venues before loading them for modification, so a venue deleted meanwhile is seen as deleted
        // (a tracked entity loaded earlier would keep its stale state). League before venues: the documented lock order.
        var venueIdsToLock = venueResolution.IdsToLock;
        var venueLockResult = await aggregateLock.AcquireVenuesAsync(venueIdsToLock, LockPurpose.Synchronization, cancellationToken);
        if (venueLockResult.IsFailure)
            return Result.Failure<SyncBatchResultDto>(venueLockResult.Error);

        var lockedVenues = (await venueRepository.GetByIdsAsync(venueIdsToLock, cancellationToken))
            .ToDictionary(venue => venue.Id);
        var venuePlan = venueResolution.Bind(lockedVenues);

        var resolvedFixtures = await idResolver.ResolveFixturesAsync(
            request.ProviderKey,
            fixtures.Select(fixture => fixture.ProviderId),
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
        new VenueBatchUpsert(venueRepository, logger).Process(request.ProviderKey, venuePlan, venueIdMap);

        var fixtureReport = new FixtureBatchUpsert(fixtureRepository, logger).Process(
            request.SportId,
            request.LeagueId,
            seasonMap,
            request.ProviderKey,
            fixtures,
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
        ExternalProviderKey providerKey,
        IReadOnlyList<ExternalProviderFixtureDto> incoming)
    {
        var fixtures = new List<ExternalProviderFixtureDto>(incoming.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var duplicateSkipped = 0;
        var failed = 0;

        foreach (var fixture in incoming)
        {
            if (string.IsNullOrWhiteSpace(fixture.ProviderId) ||
                fixture.ProviderKey is null ||
                string.IsNullOrWhiteSpace(fixture.Name) ||
                fixture.ProviderKey != providerKey ||
                (fixture.Venue is not null &&
                 (fixture.Venue.ProviderKey != providerKey ||
                  string.IsNullOrWhiteSpace(fixture.Venue.Name))))
            {
                failed++;
                continue;
            }

            // A venue without ProviderId is valid: the venue identity resolver matches it by name.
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
