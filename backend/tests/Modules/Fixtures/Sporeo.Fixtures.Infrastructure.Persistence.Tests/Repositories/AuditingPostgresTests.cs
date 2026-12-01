// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Sporeo.BuildingBlocks.Domain.Time;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

// Replaces the static SystemTimeProvider, so it runs in the PostgreSQL collection, which is not parallel.
[Collection(FixturesPostgresCollection.Name)]
public sealed class AuditingPostgresTests : IDisposable
{
    private const string DatabaseName = "sporeo_fixtures_auditing_tests";

    private readonly TimeProvider _originalTimeProvider = SystemTimeProvider.Provider;

    [Fact]
    public async Task SaveChangesAsync_SetsCreatedOn()
    {
        var fixedNow = new DateTimeOffset(2026, 9, 3, 12, 0, 0, TimeSpan.Zero);
        SystemTimeProvider.Provider = new FakeTimeProvider(fixedNow);
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync(DatabaseName);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();

        var coordinates = Coordinates.Create(52.2297, 21.0122).Value;
        var venue = Venue.CreateManually("National Stadium", coordinates: coordinates).Value;

        db.Venues.Add(venue);
        await db.SaveChangesAsync();

        venue.CreatedOn.Should().Be(fixedNow);
        venue.ModifiedOn.Should().BeNull();
        venue.DeletedOn.Should().BeNull();
    }

    [Fact]
    public async Task SaveChangesAsync_SetsDeletedOn_WhenSoftDeleted()
    {
        var createdAt = new DateTimeOffset(2026, 9, 3, 12, 0, 0, TimeSpan.Zero);
        SystemTimeProvider.Provider = new FakeTimeProvider(createdAt);
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync(
            $"{DatabaseName}_delete");
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();

        var venue = Venue.CreateManually("Arena").Value;
        db.Venues.Add(venue);
        await db.SaveChangesAsync();

        var deletedAt = createdAt.AddHours(1);
        SystemTimeProvider.Provider = new FakeTimeProvider(deletedAt);

        venue.Delete();
        await db.SaveChangesAsync();

        venue.IsDeleted.Should().BeTrue();
        venue.DeletedOn.Should().Be(deletedAt);
        venue.ModifiedOn.Should().Be(deletedAt);
    }

    public void Dispose() => SystemTimeProvider.Provider = _originalTimeProvider;
}
