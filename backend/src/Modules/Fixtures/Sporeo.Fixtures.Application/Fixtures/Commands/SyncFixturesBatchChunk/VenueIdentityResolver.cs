// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.Logging;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatchChunk;

/// <summary>
/// Decides which provider identifier every incoming venue of a chunk is synchronized under, so a stadium the
/// provider sometimes sends without its id is not stored twice.
/// </summary>
/// <remarks>
/// <para>Rules, always within the chunk's single provider:</para>
/// <list type="number">
/// <item>A venue without an id takes the id of the one venue in the chunk with the same name and a compatible country.</item>
/// <item>
/// A real id that is unknown but whose name matches an active fallback venue relinks that venue (no duplicate);
/// a deleted fallback venue marks the real id as deleted, because the deletion was deliberate.
/// </item>
/// <item>
/// A venue still without an id takes the id of the one known non-fallback venue with the same name and a
/// compatible country; otherwise it is keyed by <see cref="VenueFallbackKey"/> as before.
/// </item>
/// </list>
/// <para>
/// Read-only: nothing is locked or loaded here. Two chunks racing on the same new venue are stopped by the unique
/// index on active provider identities; the chunk executor retries the loser, which then resolves the winner's row.
/// </para>
/// </remarks>
internal sealed class VenueIdentityResolver(
    IExternalProviderIdResolver idResolver,
    ILogger logger)
{
    /// <summary>
    /// Resolves the effective provider identifier of every incoming venue.
    /// </summary>
    /// <param name="providerKey">The provider of the chunk.</param>
    /// <param name="incomingVenues">The venue payloads of the chunk's fixtures; duplicates are allowed.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The resolution; every payload in <paramref name="incomingVenues"/> has an effective identifier.</returns>
    public async Task<VenueIdentityResolution> ResolveAsync(
        ExternalProviderKey providerKey,
        IReadOnlyList<ExternalProviderFixtureVenueDto> incomingVenues,
        CancellationToken cancellationToken)
    {
        var state = new State();
        var payloads = incomingVenues.Distinct().ToList();
        var identified = payloads.Where(payload => !string.IsNullOrWhiteSpace(payload.ProviderId)).ToList();

        foreach (var payload in identified)
            state.EffectiveIds[payload] = payload.ProviderId!;

        var unidentified = MergeWithinChunk(providerKey, payloads, identified, state);

        var realIds = identified.Select(payload => payload.ProviderId!).Distinct(StringComparer.Ordinal).ToList();
        var resolvedReal = await idResolver.ResolveVenuesAsync(providerKey, realIds, cancellationToken);
        foreach (var (providerId, resolved) in resolvedReal)
            state.Register(providerId, resolved.Id, resolved.IsDeleted);

        var fallbackPayloads = await MatchByNameAsync(providerKey, unidentified, state, cancellationToken);

        // Real ids the provider sent for the first time: their venue may already exist under a fallback key.
        var unresolvedReal = identified
            .Where(payload => !resolvedReal.ContainsKey(payload.ProviderId!))
            .DistinctBy(payload => payload.ProviderId!, StringComparer.Ordinal)
            .ToList();

        var fallbackKeys = fallbackPayloads
            .Select(payload => state.EffectiveIds[payload])
            .Concat(unresolvedReal.Select(payload => VenueFallbackKey.From(payload.Name)))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        IReadOnlyDictionary<string, ResolvedId<VenueId>> resolvedFallback = fallbackKeys.Count == 0
            ? new Dictionary<string, ResolvedId<VenueId>>(StringComparer.Ordinal)
            : await idResolver.ResolveVenuesAsync(providerKey, fallbackKeys, cancellationToken);

        foreach (var payload in fallbackPayloads)
        {
            var fallbackKey = state.EffectiveIds[payload];
            if (resolvedFallback.TryGetValue(fallbackKey, out var resolved))
                state.Register(fallbackKey, resolved.Id, resolved.IsDeleted);
        }

        PlanRelinks(providerKey, unresolvedReal, fallbackPayloads, resolvedFallback, state);

        return state.ToResolution(payloads);
    }

    /// <summary>
    /// Gives a venue without an id the id of the single same-named venue in the chunk that has one.
    /// </summary>
    /// <returns>The payloads that are still without an effective identifier.</returns>
    private List<ExternalProviderFixtureVenueDto> MergeWithinChunk(
        ExternalProviderKey providerKey,
        IReadOnlyList<ExternalProviderFixtureVenueDto> payloads,
        IReadOnlyList<ExternalProviderFixtureVenueDto> identified,
        State state)
    {
        var identifiedByName = identified.ToLookup(
            payload => VenueMatching.NormalizeName(payload.Name),
            VenueMatching.NameComparer);
        var unidentified = new List<ExternalProviderFixtureVenueDto>();

        foreach (var payload in payloads.Where(payload => string.IsNullOrWhiteSpace(payload.ProviderId)))
        {
            var matchingIds = identifiedByName[VenueMatching.NormalizeName(payload.Name)]
                .Where(match => VenueMatching.CountriesCompatible(match.Country, payload.Country))
                .Select(match => match.ProviderId!)
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (matchingIds.Count == 1)
            {
                state.EffectiveIds[payload] = matchingIds[0];
                logger.LogDebug(
                    "Venue {VenueName} sent without id by {ProviderKey} matched {ProviderId} in the same chunk",
                    payload.Name,
                    providerKey,
                    matchingIds[0]);
                continue;
            }

            unidentified.Add(payload);
        }

        return unidentified;
    }

    /// <summary>
    /// Gives a venue without an id the id of the single known venue of the provider with the same name; the rest
    /// fall back to <see cref="VenueFallbackKey"/>.
    /// </summary>
    /// <returns>The payloads keyed by a fallback key.</returns>
    private async Task<List<ExternalProviderFixtureVenueDto>> MatchByNameAsync(
        ExternalProviderKey providerKey,
        IReadOnlyList<ExternalProviderFixtureVenueDto> unidentified,
        State state,
        CancellationToken cancellationToken)
    {
        if (unidentified.Count == 0)
            return [];

        // The resolver only ignores case and surrounding whitespace, so send the collapsed form as well.
        var names = unidentified
            .SelectMany(payload => new[] { payload.Name.Trim(), VenueMatching.NormalizeName(payload.Name) })
            .Distinct(VenueMatching.NameComparer)
            .ToList();
        var candidates = await idResolver.ResolveVenuesByNameAsync(providerKey, names, cancellationToken);
        var fallbackPayloads = new List<ExternalProviderFixtureVenueDto>();

        foreach (var payload in unidentified)
        {
            // Fallback venues are excluded: they are what the match is meant to replace. Grouped by provider id,
            // because a deleted and a re-created active venue may share one.
            var matches = candidates
                .Where(candidate => !VenueFallbackKey.IsFallback(candidate.ProviderId) &&
                                    VenueMatching.NamesMatch(candidate.Name, payload.Name) &&
                                    VenueMatching.CountriesCompatible(candidate.Country, payload.Country))
                .GroupBy(candidate => candidate.ProviderId, StringComparer.Ordinal)
                .ToList();

            if (matches.Count == 1)
            {
                var match = matches[0].OrderBy(candidate => candidate.IsDeleted).First();
                state.EffectiveIds[payload] = match.ProviderId;
                state.Register(match.ProviderId, match.Id, match.IsDeleted);
                logger.LogInformation(
                    "Venue {VenueName} sent without id by {ProviderKey} matched known venue {ProviderId} by name",
                    payload.Name,
                    providerKey,
                    match.ProviderId);
                continue;
            }

            if (matches.Count > 1)
            {
                logger.LogWarning(
                    "Venue {VenueName} sent without id by {ProviderKey} matches {MatchCount} known venues by name; using its fallback key",
                    payload.Name,
                    providerKey,
                    matches.Count);
            }

            state.EffectiveIds[payload] = VenueFallbackKey.From(payload.Name);
            fallbackPayloads.Add(payload);
        }

        return fallbackPayloads;
    }

    /// <summary>
    /// Plans relinking fallback venues to the real ids the provider now sends for them.
    /// </summary>
    private void PlanRelinks(
        ExternalProviderKey providerKey,
        IReadOnlyList<ExternalProviderFixtureVenueDto> unresolvedReal,
        IReadOnlyList<ExternalProviderFixtureVenueDto> fallbackPayloads,
        IReadOnlyDictionary<string, ResolvedId<VenueId>> resolvedFallback,
        State state)
    {
        // A fallback venue still serving a venue without id in this chunk keeps its key; relinking it would leave
        // that venue to be created again under the fallback key.
        var fallbackKeysInUse = fallbackPayloads
            .Select(payload => state.EffectiveIds[payload])
            .ToHashSet(StringComparer.Ordinal);

        foreach (var claim in unresolvedReal.GroupBy(payload => VenueFallbackKey.From(payload.Name), StringComparer.Ordinal))
        {
            if (!resolvedFallback.TryGetValue(claim.Key, out var fallbackVenue))
                continue;

            if (fallbackVenue.IsDeleted)
            {
                // Deleted on purpose under its name; the real id must not bring it back.
                foreach (var payload in claim)
                    state.DeletedProviderIds.Add(payload.ProviderId!);
                continue;
            }

            if (claim.Count() > 1)
            {
                logger.LogWarning(
                    "Fallback venue {FallbackKey} of {ProviderKey} matches {ClaimCount} new provider ids; not relinking it",
                    claim.Key,
                    providerKey,
                    claim.Count());
                continue;
            }

            if (fallbackKeysInUse.Contains(claim.Key))
            {
                logger.LogDebug(
                    "Fallback venue {FallbackKey} of {ProviderKey} is still used without id in this chunk; not relinking it",
                    claim.Key,
                    providerKey);
                continue;
            }

            // The country is checked by the upsert on the locked entity: the resolver does not return it.
            state.RelinkSources[claim.Single().ProviderId!] = fallbackVenue.Id;
        }
    }

    private sealed class State
    {
        public Dictionary<ExternalProviderFixtureVenueDto, string> EffectiveIds { get; } = [];

        public Dictionary<string, VenueId> ActiveVenueIds { get; } = new(StringComparer.Ordinal);

        public Dictionary<string, VenueId> RelinkSources { get; } = new(StringComparer.Ordinal);

        public HashSet<string> DeletedProviderIds { get; } = new(StringComparer.Ordinal);

        /// <summary>
        /// Records the venue behind a provider identifier; the first answer wins so later lookups cannot contradict it.
        /// </summary>
        public void Register(string providerId, VenueId venueId, bool isDeleted)
        {
            if (ActiveVenueIds.ContainsKey(providerId) || DeletedProviderIds.Contains(providerId))
                return;

            if (isDeleted)
                DeletedProviderIds.Add(providerId);
            else
                ActiveVenueIds[providerId] = venueId;
        }

        public VenueIdentityResolution ToResolution(IReadOnlyList<ExternalProviderFixtureVenueDto> payloads)
        {
            // Prefer the payload carrying the id itself: it is the provider's own record of the venue.
            var venues = payloads
                .GroupBy(payload => EffectiveIds[payload], StringComparer.Ordinal)
                .Select(group => new IdentifiedVenue(
                    group.Key,
                    group.FirstOrDefault(payload => string.Equals(payload.ProviderId, group.Key, StringComparison.Ordinal))
                    ?? group.First()))
                .ToList();

            return new VenueIdentityResolution(EffectiveIds, venues, ActiveVenueIds, RelinkSources, DeletedProviderIds);
        }
    }
}
