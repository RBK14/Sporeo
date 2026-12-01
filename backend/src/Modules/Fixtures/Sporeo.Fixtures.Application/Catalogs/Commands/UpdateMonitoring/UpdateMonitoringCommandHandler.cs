// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Caching;
using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Catalogs.Abstractions;
using Sporeo.Fixtures.Application.Catalogs.Common;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Sports.Data;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;
using Errors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Application.Catalogs.Commands.UpdateMonitoring;

/// <summary>
/// Upserts sports and leagues from the admin catalog selection and applies monitoring flags.
/// Prefer local ids when present; fall back to provider identity per item.
/// </summary>
internal sealed class UpdateMonitoringCommandHandler(
    ISportRepository sportRepository,
    ILeagueRepository leagueRepository,
    ICacheService cacheService,
    IAggregateLock aggregateLock) : ICommandHandler<UpdateMonitoringCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdateMonitoringCommand request, CancellationToken cancellationToken)
    {
        var existing = await LoadExistingAsync(request, cancellationToken);

        var lockResult = await LockExistingAsync(existing, cancellationToken);
        if (lockResult.IsFailure)
            return lockResult;

        var catalog = ProviderCatalog.None;
        if (NeedsProviderCatalog(request, existing))
        {
            var loaded = await LoadProviderCatalogAsync(request, cancellationToken);
            if (loaded is null)
                return Result.Failure(Errors.Catalog.Unavailable);

            catalog = loaded;
        }

        foreach (var sportDto in request.Sports)
        {
            var sportResult = ApplySport(sportDto, existing, catalog);
            if (sportResult.IsFailure)
                return sportResult;
        }

        return Result.Success();
    }

    private async Task<ExistingAggregates> LoadExistingAsync(
        UpdateMonitoringCommand request,
        CancellationToken cancellationToken)
    {
        var sportIds = request.Sports
            .Where(s => s.Id is not null)
            .Select(s => s.Id!)
            .Distinct()
            .ToList();

        var leagueIds = request.Sports
            .SelectMany(s => s.Leagues)
            .Where(l => l.Id is not null)
            .Select(l => l.Id!)
            .Distinct()
            .ToList();

        var sportsById = (await sportRepository.GetByIdsAsync(sportIds, cancellationToken))
            .ToDictionary(s => s.Id);

        var leaguesById = (await leagueRepository.GetByIdsAsync(leagueIds, cancellationToken))
            .ToDictionary(l => l.Id);

        var sportsByProvider = new Dictionary<(string ProviderKey, string ProviderId), Sport>();
        var leaguesByProvider = new Dictionary<(string ProviderKey, string ProviderId), League>();

        foreach (var group in request.Sports.GroupBy(s => s.ProviderKey, StringComparer.Ordinal))
        {
            var providerIds = group.Select(s => s.ProviderId).Distinct(StringComparer.Ordinal).ToList();
            var found = await sportRepository.GetByExternalProviderIdsAsync(
                ExternalProviderKey.FromValue(group.Key),
                providerIds,
                cancellationToken);
            foreach (var sport in found)
            {
                if (sport.ExternalProviderRef is { } providerRef)
                    sportsByProvider[(providerRef.ProviderKey.Value, providerRef.ProviderId)] = sport;
            }
        }

        foreach (var group in request.Sports
                     .SelectMany(s => s.Leagues)
                     .GroupBy(l => l.ProviderKey, StringComparer.Ordinal))
        {
            var providerIds = group.Select(l => l.ProviderId).Distinct(StringComparer.Ordinal).ToList();
            var found = await leagueRepository.GetByExternalProviderIdsAsync(
                ExternalProviderKey.FromValue(group.Key),
                providerIds,
                cancellationToken);
            foreach (var league in found)
            {
                if (league.ExternalProviderRef is { } providerRef)
                    leaguesByProvider[(providerRef.ProviderKey.Value, providerRef.ProviderId)] = league;
            }
        }

        return new ExistingAggregates(sportsById, leaguesById, sportsByProvider, leaguesByProvider);
    }

    /// <summary>Locks the existing sports, then leagues (the documented lock order), and rejects ones deleted meanwhile.</summary>
    private async Task<Result> LockExistingAsync(ExistingAggregates existing, CancellationToken cancellationToken)
    {
        // A sport being deleted concurrently must not get new or re-monitored leagues.
        var existingSportIds = existing.SportsById.Values
            .Concat(existing.SportsByProvider.Values)
            .Select(sport => sport.Id)
            .Distinct()
            .ToList();
        var lockResult = await aggregateLock.AcquireSportsAsync(existingSportIds, LockPurpose.AdminCommand, cancellationToken);
        if (lockResult.IsFailure)
            return lockResult;

        // The sports were loaded before the lock; check the committed state for a deletion that happened meanwhile.
        if ((await sportRepository.GetDeletedIdsAsync(existingSportIds, cancellationToken)).Count > 0)
            return Result.Failure(DomainErrors.Sport.Deleted);

        // Same for existing leagues: a league deleted meanwhile must not be re-monitored. Sports before leagues
        // is the documented lock order.
        var existingLeagueIds = existing.LeaguesById.Values
            .Concat(existing.LeaguesByProvider.Values)
            .Select(league => league.Id)
            .Distinct()
            .ToList();
        var leagueLockResult = await aggregateLock.AcquireLeaguesAsync(existingLeagueIds, LockPurpose.AdminCommand, cancellationToken);
        if (leagueLockResult.IsFailure)
            return leagueLockResult;

        if ((await leagueRepository.GetDeletedIdsAsync(existingLeagueIds, cancellationToken)).Count > 0)
            return Result.Failure(DomainErrors.League.Deleted);

        return Result.Success();
    }

    private static bool NeedsProviderCatalog(UpdateMonitoringCommand request, ExistingAggregates existing) =>
        request.Sports.Any(sportDto =>
            ResolveExistingSport(sportDto, existing.SportsById, existing.SportsByProvider) is null
            || sportDto.Leagues.Any(leagueDto =>
                leagueDto.IsMonitored
                && ResolveExistingLeague(leagueDto, existing.LeaguesById, existing.LeaguesByProvider) is null));

    /// <summary>Loads the cached provider catalog; returns null when it is unavailable.</summary>
    private async Task<ProviderCatalog?> LoadProviderCatalogAsync(
        UpdateMonitoringCommand request,
        CancellationToken cancellationToken)
    {
        var providerKeys = request.Sports
            .Select(s => s.ProviderKey)
            .Concat(request.Sports.SelectMany(s => s.Leagues.Select(l => l.ProviderKey)))
            .Distinct(StringComparer.Ordinal)
            .Select(ExternalProviderKey.FromValue)
            .ToList();

        var cachedSports = new List<ExternalProviderSportDto>();
        var cachedLeagues = new List<ExternalProviderLeagueDto>();

        foreach (var providerKey in providerKeys)
        {
            var sports = await cacheService.GetAsync<List<ExternalProviderSportDto>>(
                CatalogCacheKeys.SportsKey(providerKey),
                cancellationToken) ?? [];
            var leagues = await cacheService.GetAsync<List<ExternalProviderLeagueDto>>(
                CatalogCacheKeys.LeaguesKey(providerKey),
                cancellationToken) ?? [];

            if (sports.Count == 0 || leagues.Count == 0)
                return null;

            cachedSports.AddRange(sports);
            cachedLeagues.AddRange(leagues);
        }

        if (cachedSports.Count == 0 || cachedLeagues.Count == 0)
            return null;

        return new ProviderCatalog(
            cachedSports
                .GroupBy(s => (s.ProviderKey.Value, s.ProviderId))
                .ToDictionary(g => g.Key, g => g.First()),
            cachedLeagues
                .GroupBy(l => (l.ProviderKey.Value, l.ProviderId))
                .ToDictionary(g => g.Key, g => g.First()));
    }

    /// <summary>Resolves or creates the sport, then applies its leagues.</summary>
    private Result ApplySport(UpdateMonitoringSportDto sportCommandDto, ExistingAggregates existing, ProviderCatalog catalog)
    {
        var sportEntity = ResolveExistingSport(sportCommandDto, existing.SportsById, existing.SportsByProvider);

        if (sportCommandDto.Id is not null && sportEntity is null)
            return Result.Failure(DomainErrors.Sport.NotFound(sportCommandDto.Id));

        var sportRefResult = ExternalProviderRef.Create(
            ExternalProviderKey.FromValue(sportCommandDto.ProviderKey),
            sportCommandDto.ProviderId);
        if (sportRefResult.IsFailure)
            return sportRefResult;

        if (sportEntity is not null)
        {
            if (!sportEntity.HasProviderIdentity(sportRefResult.Value))
                return Result.Failure(Errors.Catalog.IdentityMismatch);
        }
        else
        {
            if (catalog.Sports is null
                || !catalog.Sports.TryGetValue(
                    (sportCommandDto.ProviderKey, sportCommandDto.ProviderId),
                    out var cachedSport))
            {
                return Result.Failure(Errors.Catalog.ItemNotFoundInCache);
            }

            var sportResult = Sport.Create(cachedSport.Name, sportRefResult.Value);

            if (sportResult.IsFailure)
                return sportResult;

            sportEntity = sportResult.Value;
            sportRepository.Add(sportEntity);
            existing.SportsByProvider[(sportCommandDto.ProviderKey, sportCommandDto.ProviderId)] = sportEntity;
        }

        foreach (var leagueCommandDto in sportCommandDto.Leagues)
        {
            var leagueResult = ApplyLeague(sportEntity, sportCommandDto, leagueCommandDto, existing, catalog);
            if (leagueResult.IsFailure)
                return leagueResult;
        }

        return Result.Success();
    }

    /// <summary>Re-monitors an existing league, or creates a missing monitored one from the provider catalog.</summary>
    private Result ApplyLeague(
        Sport sportEntity,
        UpdateMonitoringSportDto sportCommandDto,
        UpdateMonitoringLeagueDto leagueCommandDto,
        ExistingAggregates existing,
        ProviderCatalog catalog)
    {
        var leagueEntity = ResolveExistingLeague(leagueCommandDto, existing.LeaguesById, existing.LeaguesByProvider);

        if (leagueCommandDto.Id is not null && leagueEntity is null)
            return Result.Failure(DomainErrors.League.NotFound(leagueCommandDto.Id));

        var leagueRefResult = ExternalProviderRef.Create(
            ExternalProviderKey.FromValue(leagueCommandDto.ProviderKey),
            leagueCommandDto.ProviderId);
        if (leagueRefResult.IsFailure)
            return leagueRefResult;

        if (leagueEntity is not null)
        {
            if (!leagueEntity.HasProviderIdentity(leagueRefResult.Value))
                return Result.Failure(Errors.Catalog.IdentityMismatch);

            if (leagueEntity.SportId != sportEntity.Id)
                return Result.Failure(DomainErrors.League.InconsistentHierarchy);

            return leagueEntity.ChangeMonitoringStatus(leagueCommandDto.IsMonitored);
        }

        if (!leagueCommandDto.IsMonitored)
            return Result.Success();

        if (catalog.Leagues is null
            || !catalog.Leagues.TryGetValue(
                (leagueCommandDto.ProviderKey, leagueCommandDto.ProviderId),
                out var cachedLeague))
        {
            return Result.Failure(Errors.Catalog.ItemNotFoundInCache);
        }

        // The provider catalog links a league to its sport by the sport name; the league must belong
        // to the sport it is requested under.
        if (catalog.Sports is null
            || !catalog.Sports.TryGetValue(
                (sportCommandDto.ProviderKey, sportCommandDto.ProviderId),
                out var cachedLeagueSport)
            || cachedLeague.ProviderKey != cachedLeagueSport.ProviderKey
            || !string.Equals(cachedLeague.ProviderSportName, cachedLeagueSport.Name, StringComparison.Ordinal))
        {
            return Result.Failure(DomainErrors.League.InconsistentHierarchy);
        }

        var leagueResult = League.CreateFromProvider(
            sportEntity.Id,
            cachedLeague.Name,
            cachedLeague.Country,
            leagueRefResult.Value);

        if (leagueResult.IsFailure)
            return leagueResult;

        leagueRepository.Add(leagueResult.Value);
        existing.LeaguesByProvider[(leagueCommandDto.ProviderKey, leagueCommandDto.ProviderId)] = leagueResult.Value;

        return Result.Success();
    }

    private static Sport? ResolveExistingSport(
        UpdateMonitoringSportDto sportDto,
        IReadOnlyDictionary<SportId, Sport> sportsById,
        IReadOnlyDictionary<(string ProviderKey, string ProviderId), Sport> sportsByProvider)
    {
        if (sportDto.Id is not null && sportsById.TryGetValue(sportDto.Id, out var byId))
            return byId;

        if (sportsByProvider.TryGetValue((sportDto.ProviderKey, sportDto.ProviderId), out var byProvider))
            return byProvider;

        return null;
    }

    private static League? ResolveExistingLeague(
        UpdateMonitoringLeagueDto leagueDto,
        IReadOnlyDictionary<LeagueId, League> leaguesById,
        IReadOnlyDictionary<(string ProviderKey, string ProviderId), League> leaguesByProvider)
    {
        if (leagueDto.Id is not null && leaguesById.TryGetValue(leagueDto.Id, out var byId))
            return byId;

        if (leaguesByProvider.TryGetValue((leagueDto.ProviderKey, leagueDto.ProviderId), out var byProvider))
            return byProvider;

        return null;
    }

    private sealed record ExistingAggregates(
        Dictionary<SportId, Sport> SportsById,
        Dictionary<LeagueId, League> LeaguesById,
        Dictionary<(string ProviderKey, string ProviderId), Sport> SportsByProvider,
        Dictionary<(string ProviderKey, string ProviderId), League> LeaguesByProvider);

    private sealed record ProviderCatalog(
        Dictionary<(string ProviderKey, string ProviderId), ExternalProviderSportDto>? Sports,
        Dictionary<(string ProviderKey, string ProviderId), ExternalProviderLeagueDto>? Leagues)
    {
        public static ProviderCatalog None { get; } = new(null, null);
    }
}
