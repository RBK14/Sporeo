// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

[Collection(FixturesPostgresCollection.Name)]
public sealed class ExternalProviderIdResolverPostgresTests
{
    private const string DatabaseName = "SporeoFixturesIdResolverTests";
    private static readonly DateTimeOffset StartDate = new(2025, 9, 14, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task ResolveFixtures_ShouldMapProviderIdsToInternalIdsOfThatProviderOnly()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_Fixtures");

        var sport = Sport.Create("Football").Value;
        var fixtureA = CreateFixture(sport, "provider", "fixture-a");
        var fixtureB = CreateFixture(sport, "provider", "fixture-b");
        var otherProviderFixture = CreateFixture(sport, "other-provider", "fixture-a");
        await SaveAsync(provider, sport, fixtureA, fixtureB, otherProviderFixture);

        await using var scope = provider.CreateAsyncScope();
        var resolver = scope.ServiceProvider.GetRequiredService<IExternalProviderIdResolver>();

        var resolved = await resolver.ResolveFixturesAsync(TestProviders.Key("provider"), ["fixture-a", "fixture-b", "missing"]);

        resolved.Should().BeEquivalentTo(new Dictionary<string, ResolvedId<FixtureId>>
        {
            ["fixture-a"] = new(fixtureA.Id, IsDeleted: false),
            ["fixture-b"] = new(fixtureB.Id, IsDeleted: false)
        });
    }

    [Fact]
    public async Task ResolveVenues_ShouldMarkDeletedVenuesAndPreferAnActiveCopy()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_Venues");

        var deletedOnly = Venue.CreateFromProvider("Old", TestProviders.Ref("venue-1", "provider")).Value;
        deletedOnly.Delete();
        var deletedCopy = Venue.CreateFromProvider("Old copy", TestProviders.Ref("venue-2", "provider")).Value;
        deletedCopy.Delete();
        var activeCopy = Venue.CreateFromProvider("New", TestProviders.Ref("venue-2", "provider")).Value;
        await SaveAsync(provider, deletedOnly, deletedCopy, activeCopy);

        await using var scope = provider.CreateAsyncScope();
        var resolver = scope.ServiceProvider.GetRequiredService<IExternalProviderIdResolver>();

        var resolved = await resolver.ResolveVenuesAsync(TestProviders.Key("provider"), ["venue-1", "venue-2"]);

        resolved["venue-1"].Should().Be(new ResolvedId<VenueId>(deletedOnly.Id, IsDeleted: true));
        resolved["venue-2"].Should().Be(new ResolvedId<VenueId>(activeCopy.Id, IsDeleted: false));
    }

    [Fact]
    public async Task ResolveFixtures_WithMoreIdsThanOneQueryChunk_ShouldResolveAll()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_Chunks");

        var sport = Sport.Create("Football").Value;
        var fixtures = Enumerable.Range(1, 1_100)
            .Select(index => CreateFixture(sport, "provider", $"fixture-{index}"))
            .ToList();
        await SaveAsync(provider, [sport, .. fixtures]);

        await using var scope = provider.CreateAsyncScope();
        var resolver = scope.ServiceProvider.GetRequiredService<IExternalProviderIdResolver>();

        var resolved = await resolver.ResolveFixturesAsync(
            TestProviders.Key("provider"),
            fixtures.Select(fixture => fixture.ExternalProviderId!).Append("fixture-1"));

        resolved.Should().HaveCount(fixtures.Count);
        resolved.Values.Select(entry => entry.Id).Should().BeEquivalentTo(fixtures.Select(fixture => fixture.Id));
    }

    [Fact]
    public async Task Resolve_WithNoIds_ShouldReturnEmpty()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_Empty");

        await using var scope = provider.CreateAsyncScope();
        var resolver = scope.ServiceProvider.GetRequiredService<IExternalProviderIdResolver>();

        (await resolver.ResolveFixturesAsync(TestProviders.Key("provider"), [])).Should().BeEmpty();
        (await resolver.ResolveVenuesAsync(TestProviders.Key("provider"), [])).Should().BeEmpty();
    }

    [Fact]
    public async Task Resolve_ShouldNotTrackEntities()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_Tracking");

        var venue = Venue.CreateFromProvider("Stadium", TestProviders.Ref("venue-1", "provider")).Value;
        await SaveAsync(provider, venue);

        await using var scope = provider.CreateAsyncScope();
        var resolver = scope.ServiceProvider.GetRequiredService<IExternalProviderIdResolver>();
        var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();

        await resolver.ResolveVenuesAsync(TestProviders.Key("provider"), ["venue-1"]);

        db.ChangeTracker.Entries().Should().BeEmpty();
    }

    [Fact]
    public async Task ResolveVenuesByName_ShouldMatchIgnoringCaseAndSurroundingWhitespace()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_ByName");

        var venue = Venue.CreateFromProvider("Old Trafford", TestProviders.Ref("venue-1", "provider")).Value;
        var other = Venue.CreateFromProvider("Anfield", TestProviders.Ref("venue-2", "provider")).Value;
        await SaveAsync(provider, venue, other);

        await using var scope = provider.CreateAsyncScope();
        var resolver = scope.ServiceProvider.GetRequiredService<IExternalProviderIdResolver>();

        var candidates = await resolver.ResolveVenuesByNameAsync(
            TestProviders.Key("provider"),
            ["  OLD trafford ", "missing", "   "]);

        candidates.Should().BeEquivalentTo([new VenueNameCandidate(venue.Id, "venue-1", "Old Trafford", null, IsDeleted: false)]);
    }

    [Fact]
    public async Task ResolveVenuesByName_ShouldReturnDeletedVenuesFlagged()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_ByNameDeleted");

        var active = Venue.CreateFromProvider("Arena", TestProviders.Ref("venue-1", "provider")).Value;
        var deleted = Venue.CreateFromProvider("Arena", TestProviders.Ref("venue-2", "provider")).Value;
        deleted.Delete();
        await SaveAsync(provider, active, deleted);

        await using var scope = provider.CreateAsyncScope();
        var resolver = scope.ServiceProvider.GetRequiredService<IExternalProviderIdResolver>();

        var candidates = await resolver.ResolveVenuesByNameAsync(TestProviders.Key("provider"), ["arena"]);

        candidates.Should().BeEquivalentTo(
        [
            new VenueNameCandidate(active.Id, "venue-1", "Arena", null, IsDeleted: false),
            new VenueNameCandidate(deleted.Id, "venue-2", "Arena", null, IsDeleted: true)
        ]);
    }

    [Fact]
    public async Task ResolveVenuesByName_ShouldExcludeOtherProvidersAndManualVenues()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_ByNameScope");

        var mine = Venue.CreateFromProvider("Arena", TestProviders.Ref("venue-1", "provider")).Value;
        var otherProvider = Venue.CreateFromProvider("Arena", TestProviders.Ref("venue-1", "other-provider")).Value;
        var manual = Venue.CreateManually("Arena").Value;
        await SaveAsync(provider, mine, otherProvider, manual);

        await using var scope = provider.CreateAsyncScope();
        var resolver = scope.ServiceProvider.GetRequiredService<IExternalProviderIdResolver>();

        var candidates = await resolver.ResolveVenuesByNameAsync(TestProviders.Key("provider"), ["Arena"]);

        candidates.Select(candidate => candidate.Id).Should().BeEquivalentTo([mine.Id]);
    }

    [Fact]
    public async Task ResolveVenuesByName_ShouldReturnAddressCountry()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_ByNameCountry");

        var address = Address.Create(null, "Manchester", "England").Value;
        var withAddress = Venue.CreateFromProvider("Old Trafford", TestProviders.Ref("venue-1", "provider"), address).Value;
        var withoutAddress = Venue.CreateFromProvider("Anfield", TestProviders.Ref("venue-2", "provider")).Value;
        await SaveAsync(provider, withAddress, withoutAddress);

        await using var scope = provider.CreateAsyncScope();
        var resolver = scope.ServiceProvider.GetRequiredService<IExternalProviderIdResolver>();

        var candidates = await resolver.ResolveVenuesByNameAsync(TestProviders.Key("provider"), ["Old Trafford", "Anfield"]);

        candidates.Should().BeEquivalentTo(
        [
            new VenueNameCandidate(withAddress.Id, "venue-1", "Old Trafford", "England", IsDeleted: false),
            new VenueNameCandidate(withoutAddress.Id, "venue-2", "Anfield", null, IsDeleted: false)
        ]);
    }

    [Fact]
    public async Task ResolveVenuesByName_WithNoNames_ShouldReturnEmpty()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_ByNameEmpty");

        await using var scope = provider.CreateAsyncScope();
        var resolver = scope.ServiceProvider.GetRequiredService<IExternalProviderIdResolver>();

        (await resolver.ResolveVenuesByNameAsync(TestProviders.Key("provider"), [])).Should().BeEmpty();
        (await resolver.ResolveVenuesByNameAsync(TestProviders.Key("provider"), [" ", ""])).Should().BeEmpty();
    }

    private static Fixture CreateFixture(Sport sport, string providerName, string providerId) =>
        Fixture.CreateFromProvider(sport.Id, null, null, $"Match {providerId}", StartDate, TestProviders.Ref(providerId, providerName)).Value;

    private static async Task SaveAsync(ServiceProvider provider, params object[] entities)
    {
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
        db.AddRange(entities);
        await db.SaveChangesAsync();
    }
}
