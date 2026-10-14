using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NetTopologySuite.Geometries;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Outbox.Abstractions;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Outbox.Serialization;
using Sporeo.BuildingBlocks.Domain.Time;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Interceptors;
using Sporeo.Fixtures.Application;
using Sporeo.Fixtures.Infrastructure.Persistence.Outbox;

using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Application.Sports.Data;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.Events;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Fixtures.Infrastructure.Persistence;
using DomainCoordinates = Sporeo.Fixtures.Domain.Venues.ValueObjects.Coordinates;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing.Interceptors;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Outbox.Models;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

// Uses an in-memory database, but replaces the static SystemTimeProvider, so it must not run in parallel with the SQL Server tests.
[Collection(SqlServerCollection.Name)]
public sealed class FixturesDbContextTests : IDisposable
{
    private readonly TimeProvider _originalTimeProvider;
    private readonly ServiceProvider _serviceProvider;
    private readonly FixturesDbContext _dbContext;

    public FixturesDbContextTests()
    {
        _originalTimeProvider = SystemTimeProvider.Provider;

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IDomainEventTypeRegistry>(_ => new DomainEventTypeRegistry(
        [
            new KeyValuePair<string, Type>(FixturesOutboxTypeKeys.VenueCreatedDomainEvent, typeof(VenueCreatedDomainEvent))
        ]));
        services.AddMediatR(configuration =>
            configuration.RegisterServicesFromAssembly(typeof(FixturesDbContextTests).Assembly));
        services.AddSingleton<AuditableEntityInterceptor>();
        services.AddSingleton<VenueLocationInterceptor>();
        services.AddDbContext<FixturesDbContext>((sp, options) =>
        {
            options.UseInMemoryDatabase(Guid.NewGuid().ToString());
            options.AddInterceptors(
                sp.GetRequiredService<AuditableEntityInterceptor>(),
                sp.GetRequiredService<VenueLocationInterceptor>());
        });
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<FixturesDbContext>());

        _serviceProvider = services.BuildServiceProvider();
        _dbContext = _serviceProvider.GetRequiredService<FixturesDbContext>();
    }

    [Fact]
    public void Model_HasLocationGeographyShadowProperty()
    {
        using var relationalContext = CreateRelationalModelContext();
        var entityType = relationalContext.Model.FindEntityType(typeof(Venue));
        entityType.Should().NotBeNull();

        var location = entityType!.FindProperty("Location");
        location.Should().NotBeNull();
        location!.ClrType.Should().Be(typeof(Point));
        location.GetColumnType().Should().Be("geography");
    }

    [Fact]
    public void Model_HasFilteredUniqueExternalProviderIndexes()
    {
        var venueIndexes = _dbContext.Model.FindEntityType(typeof(Venue))!.GetIndexes();
        venueIndexes.Should().Contain(index =>
            index.GetDatabaseName() == "IX_venues_ExternalProvider"
            && index.IsUnique
            && index.GetFilter()!.Contains("IsDeleted", StringComparison.Ordinal));
    }

    [Fact]
    public void SoftDelete_QueryFilter_HidesDeletedEntities()
    {
        var entityType = _dbContext.Model.FindEntityType(typeof(Venue));
        entityType.Should().NotBeNull();
        entityType!.GetDeclaredQueryFilters().Should().NotBeEmpty();
    }

    [Fact]
    public async Task SaveChangesAsync_SetsCreatedOn_AndSynchronizesLocation()
    {
        var fixedNow = new DateTimeOffset(2026, 9, 3, 12, 0, 0, TimeSpan.Zero);
        SystemTimeProvider.Provider = new FixedTimeProvider(fixedNow);

        var coordinates = DomainCoordinates.Create(52.2297, 21.0122).Value;
        var venue = Venue.CreateManually("National Stadium", coordinates: coordinates).Value;

        _dbContext.Venues.Add(venue);
        await _dbContext.SaveChangesAsync();

        venue.CreatedOn.Should().Be(fixedNow);
        venue.ModifiedOn.Should().BeNull();
        venue.DeletedOn.Should().BeNull();

        var location = _dbContext.Entry(venue).Property<Point?>("Location").CurrentValue;
        location.Should().NotBeNull();
        location!.SRID.Should().Be(4326);
        location.X.Should().Be(21.0122);
        location.Y.Should().Be(52.2297);
    }

    [Fact]
    public async Task SaveChangesAsync_SetsDeletedOn_WhenSoftDeleted()
    {
        var createdAt = new DateTimeOffset(2026, 9, 3, 12, 0, 0, TimeSpan.Zero);
        SystemTimeProvider.Provider = new FixedTimeProvider(createdAt);

        var venue = Venue.CreateManually("Arena").Value;
        _dbContext.Venues.Add(venue);
        await _dbContext.SaveChangesAsync();

        var deletedAt = createdAt.AddHours(1);
        SystemTimeProvider.Provider = new FixedTimeProvider(deletedAt);

        venue.Delete().IsSuccess.Should().BeTrue();
        await _dbContext.SaveChangesAsync();

        venue.IsDeleted.Should().BeTrue();
        venue.DeletedOn.Should().Be(deletedAt);
        venue.ModifiedOn.Should().Be(deletedAt);
    }

    [Fact]
    public async Task SaveChangesAsync_ClearsLocation_WhenCoordinatesRemoved()
    {
        var coordinates = DomainCoordinates.Create(50.0, 19.0).Value;
        var venue = Venue.CreateFromProvider("Hall", TestProviders.Ref("hall-1", "thesportsdb"), coordinates: coordinates).Value;
        _dbContext.Venues.Add(venue);
        await _dbContext.SaveChangesAsync();

        venue.SyncExternalData("Hall Updated", coordinates: null).IsSuccess.Should().BeTrue();
        venue.Coordinates.Should().BeNull();
        await _dbContext.SaveChangesAsync();

        _dbContext.Entry(venue).Property<Point?>("Location").CurrentValue.Should().BeNull();
    }

    [Fact]
    public async Task SaveChangesAsync_PersistsVenueAndOutboxMessageAtomically()
    {
        var venue = Venue.CreateFromProvider(
            "Wembley",
            TestProviders.Ref("venue-1", "thesportsdb"),
            Address.Create(null, "London", "England").Value).Value;

        _dbContext.Venues.Add(venue);
        await _dbContext.SaveChangesAsync();

        var outbox = await _dbContext.OutboxMessages.SingleAsync();
        outbox.Type.Should().Be(FixturesOutboxTypeKeys.VenueCreatedDomainEvent);
        outbox.Status.Should().Be(OutboxMessageStatus.Pending);
        venue.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task SaveChangesAsync_WithCoordinates_ShouldNotPersistOutboxMessage()
    {
        var venue = Venue.CreateFromProvider(
            "Wembley",
            TestProviders.Ref("venue-2", "thesportsdb"),
            Address.Create(null, "London", "England").Value,
            DomainCoordinates.Create(51.5557, -0.2795).Value).Value;

        _dbContext.Venues.Add(venue);
        await _dbContext.SaveChangesAsync();

        (await _dbContext.OutboxMessages.CountAsync()).Should().Be(0);
        venue.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void DependencyInjection_RegistersUnitOfWorkAndInterceptors()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:fixtures-db"] = "Server=(localdb)\\mssqllocaldb;Database=SporeoFixturesTests;Trusted_Connection=True;"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication();
        services.AddPersistence(configuration);

        using var provider = services.BuildServiceProvider();

        provider.GetService<AuditableEntityInterceptor>().Should().NotBeNull();
        provider.GetService<VenueLocationInterceptor>().Should().NotBeNull();
        provider.GetService<IUnitOfWork>().Should().NotBeNull();
        provider.GetService<IPublisher>().Should().NotBeNull();
        provider.GetService<ISqlConnectionFactory>().Should().NotBeNull();
        provider.GetService<IFixtureRepository>().Should().NotBeNull();
        provider.GetService<IVenueRepository>().Should().NotBeNull();
        provider.GetService<ILeagueRepository>().Should().NotBeNull();
        provider.GetService<ISeasonRepository>().Should().NotBeNull();
        provider.GetService<ISportRepository>().Should().NotBeNull();
    }

    public void Dispose()
    {
        SystemTimeProvider.Provider = _originalTimeProvider;
        _dbContext.Dispose();
        _serviceProvider.Dispose();
    }

    private static FixturesDbContext CreateRelationalModelContext()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IDomainEventTypeRegistry>(_ => new DomainEventTypeRegistry(
        [
            new KeyValuePair<string, Type>(FixturesOutboxTypeKeys.VenueCreatedDomainEvent, typeof(VenueCreatedDomainEvent))
        ]));
        services.AddMediatR(configuration =>
            configuration.RegisterServicesFromAssembly(typeof(FixturesDbContextTests).Assembly));
        services.AddSingleton<AuditableEntityInterceptor>();
        services.AddSingleton<VenueLocationInterceptor>();
        services.AddDbContext<FixturesDbContext>((sp, options) =>
        {
            options.UseSqlServer(
                "Server=(localdb)\\mssqllocaldb;Database=SporeoFixturesModelTests;Trusted_Connection=True;",
                sql => sql.UseNetTopologySuite());
            options.AddInterceptors(
                sp.GetRequiredService<AuditableEntityInterceptor>(),
                sp.GetRequiredService<VenueLocationInterceptor>());
        });

        return services.BuildServiceProvider().GetRequiredService<FixturesDbContext>();
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
