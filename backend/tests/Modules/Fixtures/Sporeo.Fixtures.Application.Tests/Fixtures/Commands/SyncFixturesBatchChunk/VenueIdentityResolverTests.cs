// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatchChunk;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Tests.Fixtures.Commands.SyncFixturesBatchChunk;

public sealed class VenueIdentityResolverTests
{
    private const string Name = "Campos de Sport de El Sardinero";

    private static readonly ExternalProviderKey Key = TestProviders.Key();

    private readonly IExternalProviderIdResolver _idResolver = Substitute.For<IExternalProviderIdResolver>();
    private readonly Dictionary<string, ResolvedId<VenueId>> _resolved = new(StringComparer.Ordinal);
    private readonly List<VenueNameCandidate> _candidates = [];

    public VenueIdentityResolverTests()
    {
        _idResolver.ResolveVenuesAsync(Arg.Any<ExternalProviderKey>(), Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
            .Returns(call => _resolved
                .Where(entry => call.Arg<IEnumerable<string>>().Contains(entry.Key))
                .ToDictionary(entry => entry.Key, entry => entry.Value));
        _idResolver.ResolveVenuesByNameAsync(Arg.Any<ExternalProviderKey>(), Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
            .Returns(_ => _candidates);
    }

    [Fact]
    public async Task ResolveAsync_VenueWithoutIdAndSameNamedVenueWithIdInChunk_ShouldTakeThatId()
    {
        var withId = Venue("16202", Name);
        var withoutId = Venue(null, "  campos de sport  de el SARDINERO ");

        var resolution = await ResolveAsync(withId, withoutId);

        resolution.EffectiveIdOf(withoutId).Should().Be("16202");
        resolution.Venues.Should().ContainSingle().Which.Data.Should().Be(withId);
    }

    [Fact]
    public async Task ResolveAsync_VenueWithoutIdMatchingOneKnownVenueByName_ShouldTakeItsId()
    {
        var venueId = VenueId.New();
        _candidates.Add(new VenueNameCandidate(venueId, "16202", Name, "Spain", IsDeleted: false));
        _candidates.Add(new VenueNameCandidate(VenueId.New(), VenueFallbackKey.From(Name), Name, null, IsDeleted: false));
        var withoutId = Venue(null, Name, country: "spain");

        var resolution = await ResolveAsync(withoutId);

        resolution.EffectiveIdOf(withoutId).Should().Be("16202");
        resolution.ActiveVenueIds.Should().ContainKey("16202").WhoseValue.Should().Be(venueId);
        resolution.IdsToLock.Should().ContainSingle().Which.Should().Be(venueId);
    }

    [Fact]
    public async Task ResolveAsync_VenueWithoutIdMatchingSeveralKnownVenues_ShouldUseFallbackKey()
    {
        _candidates.Add(new VenueNameCandidate(VenueId.New(), "1", Name, null, IsDeleted: false));
        _candidates.Add(new VenueNameCandidate(VenueId.New(), "2", Name, null, IsDeleted: false));
        var withoutId = Venue(null, Name);

        var resolution = await ResolveAsync(withoutId);

        resolution.EffectiveIdOf(withoutId).Should().Be(VenueFallbackKey.From(Name));
    }

    [Fact]
    public async Task ResolveAsync_VenueWithoutIdMatchingKnownVenueInOtherCountry_ShouldUseFallbackKey()
    {
        _candidates.Add(new VenueNameCandidate(VenueId.New(), "1", Name, "Portugal", IsDeleted: false));
        var withoutId = Venue(null, Name, country: "Spain");

        var resolution = await ResolveAsync(withoutId);

        resolution.EffectiveIdOf(withoutId).Should().Be(VenueFallbackKey.From(Name));
    }

    [Fact]
    public async Task ResolveAsync_NewRealIdWithActiveFallbackVenue_ShouldPlanRelink()
    {
        var fallbackVenueId = VenueId.New();
        _resolved[VenueFallbackKey.From(Name)] = new ResolvedId<VenueId>(fallbackVenueId, IsDeleted: false);
        var withId = Venue("16202", Name);

        var resolution = await ResolveAsync(withId);

        resolution.EffectiveIdOf(withId).Should().Be("16202");
        resolution.RelinkSources.Should().ContainKey("16202").WhoseValue.Should().Be(fallbackVenueId);
        resolution.IdsToLock.Should().ContainSingle().Which.Should().Be(fallbackVenueId);
    }

    [Fact]
    public async Task ResolveAsync_NewRealIdWithDeletedFallbackVenue_ShouldTreatRealIdAsDeleted()
    {
        _resolved[VenueFallbackKey.From(Name)] = new ResolvedId<VenueId>(VenueId.New(), IsDeleted: true);

        var resolution = await ResolveAsync(Venue("16202", Name));

        resolution.DeletedProviderIds.Should().Contain("16202");
        resolution.RelinkSources.Should().BeEmpty();
        resolution.IdsToLock.Should().BeEmpty();
    }

    [Fact]
    public async Task ResolveAsync_TwoNewRealIdsClaimingOneFallbackVenue_ShouldNotPlanRelink()
    {
        _resolved[VenueFallbackKey.From(Name)] = new ResolvedId<VenueId>(VenueId.New(), IsDeleted: false);
        var first = Venue("16202", Name);
        var second = Venue("99999", Name);

        var resolution = await ResolveAsync(first, second);

        resolution.RelinkSources.Should().BeEmpty();
        resolution.EffectiveIdOf(first).Should().Be("16202");
        resolution.EffectiveIdOf(second).Should().Be("99999");
        resolution.IdsToLock.Should().BeEmpty();
    }

    [Fact]
    public async Task ResolveAsync_FallbackVenueStillUsedWithoutIdInChunk_ShouldNotPlanRelink()
    {
        var fallbackVenueId = VenueId.New();
        _resolved[VenueFallbackKey.From(Name)] = new ResolvedId<VenueId>(fallbackVenueId, IsDeleted: false);
        var withId = Venue("16202", Name, country: "Spain");
        var withoutId = Venue(null, Name, country: "France");

        var resolution = await ResolveAsync(withId, withoutId);

        resolution.RelinkSources.Should().BeEmpty();
        resolution.EffectiveIdOf(withId).Should().Be("16202");
        resolution.EffectiveIdOf(withoutId).Should().Be(VenueFallbackKey.From(Name));
        resolution.ActiveVenueIds.Should().ContainKey(VenueFallbackKey.From(Name)).WhoseValue.Should().Be(fallbackVenueId);
    }

    [Fact]
    public async Task ResolveAsync_KnownRealId_ShouldNotLookUpFallbackKey()
    {
        var venueId = VenueId.New();
        _resolved["16202"] = new ResolvedId<VenueId>(venueId, IsDeleted: false);
        _resolved[VenueFallbackKey.From(Name)] = new ResolvedId<VenueId>(VenueId.New(), IsDeleted: false);

        var resolution = await ResolveAsync(Venue("16202", Name));

        resolution.ActiveVenueIds.Should().ContainSingle().Which.Value.Should().Be(venueId);
        resolution.RelinkSources.Should().BeEmpty();
        await _idResolver.Received(1).ResolveVenuesAsync(Key, Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>());
    }

    private Task<VenueIdentityResolution> ResolveAsync(params ExternalProviderFixtureVenueDto[] venues) =>
        new VenueIdentityResolver(_idResolver, NullLogger.Instance).ResolveAsync(Key, venues, CancellationToken.None);

    private static ExternalProviderFixtureVenueDto Venue(string? providerId, string name, string? country = null) =>
        new(Key, providerId, name, null, null, country, null, null);
}
