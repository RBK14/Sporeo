// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatchChunk;

/// <summary>
/// An incoming venue paired with the provider identifier it is synchronized under.
/// </summary>
/// <param name="ProviderId">
/// The effective provider identifier: the id sent by the provider, the id of an already known venue with the same
/// name, or a <see cref="VenueFallbackKey"/>.
/// </param>
/// <param name="Data">The venue payload; its own <see cref="ExternalProviderFixtureVenueDto.ProviderId"/> may be null.</param>
internal sealed record IdentifiedVenue(string ProviderId, ExternalProviderFixtureVenueDto Data);

/// <summary>
/// The venues of a chunk after the locked entities are loaded, ready for <see cref="VenueBatchUpsert"/>.
/// </summary>
/// <param name="Venues">The venues to upsert, one per effective provider identifier.</param>
/// <param name="ExistingVenues">Locked active venues keyed by effective provider identifier.</param>
/// <param name="RelinkSources">
/// Locked active fallback venues keyed by the real provider identifier they should be relinked to.
/// </param>
/// <param name="DeletedProviderIds">Effective provider identifiers whose venue is deleted and must not be re-created.</param>
internal sealed record VenueUpsertPlan(
    IReadOnlyList<IdentifiedVenue> Venues,
    IReadOnlyDictionary<string, Venue> ExistingVenues,
    IReadOnlyDictionary<string, Venue> RelinkSources,
    IReadOnlySet<string> DeletedProviderIds);

/// <summary>
/// Outcome of <see cref="VenueIdentityResolver"/>: which provider identifier each incoming venue is synchronized
/// under, and which internal venues must be locked for that.
/// </summary>
internal sealed class VenueIdentityResolution
{
    private readonly IReadOnlyDictionary<ExternalProviderFixtureVenueDto, string> _effectiveIds;

    /// <summary>
    /// Initializes a new instance of the <see cref="VenueIdentityResolution"/> class.
    /// </summary>
    /// <param name="effectiveIds">The effective provider identifier of every incoming venue payload (record equality).</param>
    /// <param name="venues">The venues to upsert, one per effective provider identifier.</param>
    /// <param name="activeVenueIds">Active internal venues keyed by effective provider identifier.</param>
    /// <param name="relinkSources">Active fallback venues keyed by the real provider identifier to relink them to.</param>
    /// <param name="deletedProviderIds">Effective provider identifiers whose venue is deleted.</param>
    public VenueIdentityResolution(
        IReadOnlyDictionary<ExternalProviderFixtureVenueDto, string> effectiveIds,
        IReadOnlyList<IdentifiedVenue> venues,
        IReadOnlyDictionary<string, VenueId> activeVenueIds,
        IReadOnlyDictionary<string, VenueId> relinkSources,
        IReadOnlySet<string> deletedProviderIds)
    {
        _effectiveIds = effectiveIds;
        Venues = venues;
        ActiveVenueIds = activeVenueIds;
        RelinkSources = relinkSources;
        DeletedProviderIds = deletedProviderIds;
    }

    /// <summary>
    /// Gets the venues to upsert, one per effective provider identifier, in incoming order.
    /// </summary>
    public IReadOnlyList<IdentifiedVenue> Venues { get; }

    /// <summary>
    /// Gets the active internal venues keyed by effective provider identifier.
    /// </summary>
    public IReadOnlyDictionary<string, VenueId> ActiveVenueIds { get; }

    /// <summary>
    /// Gets the active fallback venues keyed by the real provider identifier they should be relinked to.
    /// </summary>
    public IReadOnlyDictionary<string, VenueId> RelinkSources { get; }

    /// <summary>
    /// Gets the effective provider identifiers whose venue is deleted and must not be re-created.
    /// </summary>
    public IReadOnlySet<string> DeletedProviderIds { get; }

    /// <summary>
    /// Gets every active venue the upsert may modify; they must be locked before they are loaded.
    /// </summary>
    public IReadOnlyList<VenueId> IdsToLock =>
        ActiveVenueIds.Values.Concat(RelinkSources.Values).Distinct().ToList();

    /// <summary>
    /// Gets the effective provider identifier of an incoming venue payload.
    /// </summary>
    /// <param name="venue">A venue payload that was passed to the resolver.</param>
    /// <returns>The provider identifier the venue is synchronized under.</returns>
    public string EffectiveIdOf(ExternalProviderFixtureVenueDto venue) => _effectiveIds[venue];

    /// <summary>
    /// Points a fixture's venue at its effective provider identifier, so the fixture upsert links it without
    /// knowing about name matching or fallback keys.
    /// </summary>
    /// <param name="fixture">A fixture whose venue (if any) was passed to the resolver.</param>
    /// <returns>The fixture with the venue provider identifier replaced, or the fixture itself when it has no venue.</returns>
    public ExternalProviderFixtureDto Rewrite(ExternalProviderFixtureDto fixture) =>
        fixture.Venue is null
            ? fixture
            : fixture with { Venue = fixture.Venue with { ProviderId = EffectiveIdOf(fixture.Venue) } };

    /// <summary>
    /// Combines the resolution with the venues loaded under the lock.
    /// </summary>
    /// <param name="lockedVenues">The venues loaded after locking <see cref="IdsToLock"/>, keyed by internal id.</param>
    /// <returns>The plan for the venue upsert.</returns>
    public VenueUpsertPlan Bind(IReadOnlyDictionary<VenueId, Venue> lockedVenues)
    {
        var existing = SelectLoaded(ActiveVenueIds, lockedVenues);
        var relinkSources = SelectLoaded(RelinkSources, lockedVenues);

        // A venue resolved as active but missing after the lock was deleted in between: treat it as deleted.
        // For a relink that means the fallback venue was deleted, which is respected for the real id too.
        var deleted = new HashSet<string>(DeletedProviderIds, StringComparer.Ordinal);
        deleted.UnionWith(ActiveVenueIds.Keys.Where(providerId => !existing.ContainsKey(providerId)));
        deleted.UnionWith(RelinkSources.Keys.Where(providerId => !relinkSources.ContainsKey(providerId)));

        return new VenueUpsertPlan(Venues, existing, relinkSources, deleted);
    }

    private static Dictionary<string, Venue> SelectLoaded(
        IReadOnlyDictionary<string, VenueId> ids,
        IReadOnlyDictionary<VenueId, Venue> loaded) =>
        ids
            .Where(entry => loaded.ContainsKey(entry.Value))
            .ToDictionary(entry => entry.Key, entry => loaded[entry.Value], StringComparer.Ordinal);
}
