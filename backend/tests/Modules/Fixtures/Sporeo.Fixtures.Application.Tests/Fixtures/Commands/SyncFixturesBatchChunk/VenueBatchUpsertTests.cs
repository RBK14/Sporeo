// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatchChunk;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Tests.Fixtures.Commands.SyncFixturesBatchChunk;

public sealed class VenueBatchUpsertTests
{
    private const string Name = "Campos de Sport de El Sardinero";
    private const string RealId = "16202";

    private static readonly ExternalProviderKey Key = TestProviders.Key();

    private readonly IExternalProviderIdResolver _idResolver = Substitute.For<IExternalProviderIdResolver>();
    private readonly IVenueRepository _venueRepository = Substitute.For<IVenueRepository>();
    private readonly Dictionary<string, ResolvedId<VenueId>> _resolved = new(StringComparer.Ordinal);
    private readonly List<VenueNameCandidate> _candidates = [];
    private Venue? _added;

    public VenueBatchUpsertTests()
    {
        _idResolver.ResolveVenuesAsync(Arg.Any<ExternalProviderKey>(), Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
            .Returns(call => _resolved
                .Where(entry => call.Arg<IEnumerable<string>>().Contains(entry.Key))
                .ToDictionary(entry => entry.Key, entry => entry.Value));
        _idResolver.ResolveVenuesByNameAsync(Arg.Any<ExternalProviderKey>(), Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
            .Returns(_ => _candidates);

        _venueRepository.When(repository => repository.Add(Arg.Any<Venue>()))
            .Do(call => _added = call.Arg<Venue>());
    }

    [Fact]
    public async Task Process_FallbackVenueAndNewRealIdInSameCountry_ShouldRelinkTheSameVenue()
    {
        var coordinates = Coordinates.Create(43.4667, -3.8).Value;
        var fallbackVenue = FallbackVenue("Spain", coordinates);
        _resolved[VenueFallbackKey.From(Name)] = new ResolvedId<VenueId>(fallbackVenue.Id, IsDeleted: false);

        var plan = await PlanAsync([VenueDto(RealId, Name, country: "Spain")], fallbackVenue);

        var venueIdMap = Process(plan);

        fallbackVenue.ExternalProviderId.Should().Be(RealId);
        fallbackVenue.Coordinates.Should().Be(coordinates);
        _venueRepository.DidNotReceive().Add(Arg.Any<Venue>());
        venueIdMap.Should().ContainKey(RealId).WhoseValue.Should().Be(fallbackVenue.Id);
    }

    [Fact]
    public async Task Process_FallbackVenueInOtherCountry_ShouldCreateSeparateVenueForRealId()
    {
        var fallbackVenue = FallbackVenue("Spain");
        _resolved[VenueFallbackKey.From(Name)] = new ResolvedId<VenueId>(fallbackVenue.Id, IsDeleted: false);

        var plan = await PlanAsync([VenueDto(RealId, Name, country: "Poland")], fallbackVenue);

        var venueIdMap = Process(plan);

        fallbackVenue.ExternalProviderId.Should().Be(VenueFallbackKey.From(Name));
        _venueRepository.Received(1).Add(Arg.Is<Venue>(venue => venue.ExternalProviderId == RealId && venue.Name == Name));
        _added.Should().NotBeNull();
        venueIdMap.Should().ContainKey(RealId).WhoseValue.Should().Be(_added!.Id);
        venueIdMap[RealId].Should().NotBe(fallbackVenue.Id);
    }

    [Fact]
    public async Task Process_ManuallyEditedFallbackVenue_ShouldRelinkButKeepItsName()
    {
        var fallbackVenue = FallbackVenue("Spain");
        fallbackVenue.UpdateManually("Manual Name").IsSuccess.Should().BeTrue();
        _resolved[VenueFallbackKey.From(Name)] = new ResolvedId<VenueId>(fallbackVenue.Id, IsDeleted: false);

        var plan = await PlanAsync([VenueDto(RealId, Name, country: "Spain")], fallbackVenue);

        var venueIdMap = Process(plan);

        fallbackVenue.ExternalProviderId.Should().Be(RealId);
        fallbackVenue.Name.Should().Be("Manual Name");
        fallbackVenue.IsManuallyEdited.Should().BeTrue();
        _venueRepository.DidNotReceive().Add(Arg.Any<Venue>());
        venueIdMap.Should().ContainKey(RealId).WhoseValue.Should().Be(fallbackVenue.Id);
    }

    [Fact]
    public async Task Process_FallbackVenueAlreadyRelinkedToOtherId_ShouldCreateSeparateVenue()
    {
        var fallbackVenue = FallbackVenue("Spain");
        _resolved[VenueFallbackKey.From(Name)] = new ResolvedId<VenueId>(fallbackVenue.Id, IsDeleted: false);
        var plan = await PlanAsync([VenueDto(RealId, Name, country: "Spain")], fallbackVenue);

        // Another chunk relinked the venue between the resolution and the lock.
        fallbackVenue.RelinkToProvider(TestProviders.Ref("99999")).IsSuccess.Should().BeTrue();

        var venueIdMap = Process(plan);

        fallbackVenue.ExternalProviderId.Should().Be("99999");
        _venueRepository.Received(1).Add(Arg.Is<Venue>(venue => venue.ExternalProviderId == RealId));
        venueIdMap.Should().ContainKey(RealId).WhoseValue.Should().Be(_added!.Id);
    }

    [Fact]
    public async Task Process_RelinkOfDeletedFallbackVenueFails_ShouldSkipVenueWithoutCreating()
    {
        var fallbackVenue = FallbackVenue("Spain");
        _resolved[VenueFallbackKey.From(Name)] = new ResolvedId<VenueId>(fallbackVenue.Id, IsDeleted: false);
        var plan = await PlanAsync([VenueDto(RealId, Name, country: "Spain")], fallbackVenue);
        fallbackVenue.Delete();

        var venueIdMap = Process(plan);

        fallbackVenue.ExternalProviderId.Should().Be(VenueFallbackKey.From(Name));
        _venueRepository.DidNotReceive().Add(Arg.Any<Venue>());
        venueIdMap.Should().NotContainKey(RealId);
    }

    private static Venue FallbackVenue(string country, Coordinates? coordinates = null) =>
        Venue.CreateFromProvider(
            Name,
            TestProviders.Ref(VenueFallbackKey.From(Name)),
            Address.Create(null, null, country).Value,
            coordinates).Value;

    private static ExternalProviderFixtureVenueDto VenueDto(string? providerId, string name, string? country = null) =>
        new(Key, providerId, name, null, null, country, null, null);

    private async Task<VenueUpsertPlan> PlanAsync(
        ExternalProviderFixtureVenueDto[] incoming,
        params Venue[] lockedVenues)
    {
        var resolution = await new VenueIdentityResolver(_idResolver, NullLogger.Instance)
            .ResolveAsync(Key, incoming, CancellationToken.None);

        return resolution.Bind(lockedVenues.ToDictionary(venue => venue.Id));
    }

    private Dictionary<string, VenueId> Process(VenueUpsertPlan plan)
    {
        var venueIdMap = new Dictionary<string, VenueId>(StringComparer.Ordinal);
        new VenueBatchUpsert(_venueRepository, NullLogger.Instance).Process(Key, plan, venueIdMap);
        return venueIdMap;
    }
}
