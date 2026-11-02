using Microsoft.Extensions.Logging;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatch;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;
using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatchChunk;

/// <summary>
/// Upserts fixtures from external payloads into the local fixture repository.
/// </summary>
internal sealed class FixtureBatchUpsert(
    IFixtureRepository fixtureRepository,
    ILogger logger)
{
    public SyncBatchResultDto Process(
        SportId sportId,
        LeagueId leagueId,
        IReadOnlyDictionary<string, SeasonId> seasonMap,
        ExternalProviderKey providerKey,
        IReadOnlyList<ExternalProviderFixtureDto> incomingFixtures,
        Dictionary<string, Fixture> existingFixtures,
        IReadOnlySet<string> deletedFixtureIds,
        Dictionary<string, VenueId> venueIdMap)
    {
        var inserted = 0;
        var updated = 0;
        var skipped = 0;
        var failed = 0;
        var skippedDeletedFixtures = 0;
        var skippedDeletedSeasons = 0;

        foreach (var incomingFixture in incomingFixtures)
        {
            VenueId? venueId = null;
            // The handler rewrote the venue to its effective provider id; an unmapped one stays without a venue.
            if (incomingFixture.Venue?.ProviderId is { } venueProviderId &&
                venueIdMap.TryGetValue(venueProviderId, out var mappedVenueId))
            {
                venueId = mappedVenueId;
            }

            SeasonId? seasonId = null;
            if (!string.IsNullOrWhiteSpace(incomingFixture.SeasonName) &&
                seasonMap.TryGetValue(incomingFixture.SeasonName, out var mappedSeasonId))
            {
                seasonId = mappedSeasonId;
            }
            else if (!string.IsNullOrWhiteSpace(incomingFixture.SeasonName))
            {
                // Every incoming season is ensured before the upsert, so an unmapped name means the season is deleted.
                skipped++;
                skippedDeletedSeasons++;
                logger.LogDebug(
                    "Fixture {ProviderKey}/{ProviderId} skipped during sync: season {SeasonName} is deleted",
                    providerKey,
                    incomingFixture.ProviderId,
                    incomingFixture.SeasonName);
                continue;
            }

            if (existingFixtures.TryGetValue(incomingFixture.ProviderId, out var fixture))
            {
                if (fixture.Status == FixtureStatus.Finished)
                    continue;

                var syncResult = fixture.SyncFromProvider(
                    sportId,
                    leagueId,
                    seasonId,
                    incomingFixture.Name,
                    incomingFixture.StartDate,
                    incomingFixture.Status,
                    venueId);

                if (syncResult.IsFailure)
                {
                    if (syncResult.Error == Errors.Fixture.LockedForSync)
                    {
                        skipped++;
                        logger.LogInformation(
                            "Fixture {ProviderKey}/{ProviderId} skipped during sync: {ErrorCode}",
                            providerKey,
                            incomingFixture.ProviderId,
                            syncResult.Error.Code);
                    }
                    else
                    {
                        failed++;
                        logger.LogWarning(
                            "Fixture {ProviderKey}/{ProviderId} sync failed: {ErrorCode}",
                            providerKey,
                            incomingFixture.ProviderId,
                            syncResult.Error.Code);
                    }

                    continue;
                }

                updated++;
                continue;
            }

            if (deletedFixtureIds.Contains(incomingFixture.ProviderId))
            {
                // Deleted on purpose; do not re-create it as a new fixture.
                skipped++;
                skippedDeletedFixtures++;
                logger.LogDebug(
                    "Fixture {ProviderKey}/{ProviderId} skipped during sync: fixture is deleted",
                    providerKey,
                    incomingFixture.ProviderId);
                continue;
            }

            var providerRefResult = ExternalProviderRef.Create(providerKey, incomingFixture.ProviderId);
            var newFixtureResult = providerRefResult.IsFailure
                ? Result.Failure<Fixture>(providerRefResult.Error)
                : Fixture.CreateFromProvider(
                    sportId,
                    leagueId,
                    seasonId,
                    incomingFixture.Name,
                    incomingFixture.StartDate,
                    providerRefResult.Value);

            if (newFixtureResult.IsFailure)
            {
                failed++;
                logger.LogWarning(
                    "Failed to create fixture {ProviderKey}/{ProviderId}: {ErrorCode}",
                    providerKey,
                    incomingFixture.ProviderId,
                    newFixtureResult.Error.Code);
                continue;
            }

            var newFixture = newFixtureResult.Value;
            var applyResult = newFixture.SyncFromProvider(
                sportId,
                leagueId,
                seasonId,
                incomingFixture.Name,
                incomingFixture.StartDate,
                incomingFixture.Status,
                venueId);

            if (applyResult.IsFailure)
            {
                failed++;
                logger.LogWarning(
                    "Fixture {ProviderKey}/{ProviderId} initial sync failed: {ErrorCode}",
                    providerKey,
                    incomingFixture.ProviderId,
                    applyResult.Error.Code);
                continue;
            }

            fixtureRepository.Add(newFixture);
            inserted++;
        }

        if (skippedDeletedFixtures > 0 || skippedDeletedSeasons > 0)
        {
            logger.LogInformation(
                "Fixture sync skipped soft-deleted data for {ProviderKey}: DeletedFixtures={DeletedFixtures}, FixturesOfDeletedSeasons={FixturesOfDeletedSeasons}",
                providerKey,
                skippedDeletedFixtures,
                skippedDeletedSeasons);
        }

        return SyncBatchResultDto.Create(inserted, updated, skipped, failed);
    }
}
