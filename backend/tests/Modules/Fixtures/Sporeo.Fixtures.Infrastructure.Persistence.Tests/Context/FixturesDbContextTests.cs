using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NetTopologySuite.Geometries;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.BuildingBlocks.Domain.Time;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Interceptors;
using Sporeo.Fixtures.Application;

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
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Fixtures.Infrastructure.Persistence;
using DomainCoordinates = Sporeo.Fixtures.Domain.Venues.ValueObjects.Coordinates;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

// Uses an in-memory database, but replaces the static SystemTimeProvider, so it must not run in parallel with the PostgreSQL tests.
[Collection(FixturesPostgresCollection.Name)]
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
        services.AddMediatR(configuration =>
            configuration.RegisterServicesFromAssembly(typeof(FixturesDbContextTests).Assembly));
        services.AddSingleton<AuditableEntityInterceptor>();
        services.AddDbContext<FixturesDbContext>((sp, options) =>
        {
            options.UseInMemoryDatabase(Guid.NewGuid().ToString());
            options.AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>());
        });
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<FixturesDbContext>());

        _serviceProvider = services.BuildServiceProvider();
        _dbContext = _serviceProvider.GetRequiredService<FixturesDbContext>();
    }

    [Fact]
    public void Model_HasLocationAsStoredGeneratedGeographyShadowProperty()
    {
        using var relationalContext = CreateRelationalModelContext();
        var entityType = relationalContext.Model.FindEntityType(typeof(Venue));
        entityType.Should().NotBeNull();

        var location = entityType!.FindProperty("Location");
        location.Should().NotBeNull();
        location!.ClrType.Should().Be(typeof(Point));
        location.GetColumnType().Should().Be("geography (point, 4326)");
        location.GetComputedColumnSql().Should().Contain("ST_MakePoint(longitude::double precision, latitude::double precision)");
        location.GetIsStored().Should().BeTrue();
        location.ValueGenerated.Should().Be(ValueGenerated.OnAddOrUpdate);
    }

    [Fact]
    public void Model_HasFilteredUniqueExternalProviderIndexes()
    {
        var venueIndexes = _dbContext.Model.FindEntityType(typeof(Venue))!.GetIndexes();
        venueIndexes.Should().Contain(index =>
            index.GetDatabaseName() == "ix_venues_external_provider"
            && index.IsUnique
            && index.GetFilter()!.Contains("is_deleted", StringComparison.Ordinal));
    }

    [Fact]
    public void SoftDelete_QueryFilter_HidesDeletedEntities()
    {
        var entityType = _dbContext.Model.FindEntityType(typeof(Venue));
        entityType.Should().NotBeNull();
        entityType!.GetDeclaredQueryFilters().Should().NotBeEmpty();
    }

    [Fact]
    public async Task SaveChangesAsync_SetsCreatedOn()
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

        venue.Delete();
        await _dbContext.SaveChangesAsync();

        venue.IsDeleted.Should().BeTrue();
        venue.DeletedOn.Should().Be(deletedAt);
        venue.ModifiedOn.Should().Be(deletedAt);
    }

    [Fact]
    public void DependencyInjection_RegistersUnitOfWorkAndInterceptors()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:fixtures-db"] = "Host=localhost;Database=sporeo_fixtures_tests;Username=postgres;Password=postgres"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication();
        services.AddPersistence(configuration);

        using var provider = services.BuildServiceProvider();

        provider.GetService<AuditableEntityInterceptor>().Should().NotBeNull();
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
        services.AddMediatR(configuration =>
            configuration.RegisterServicesFromAssembly(typeof(FixturesDbContextTests).Assembly));
        services.AddSingleton<AuditableEntityInterceptor>();
        services.AddDbContext<FixturesDbContext>((sp, options) =>
        {
            options.UseNpgsql(
                "Host=localhost;Database=sporeo_fixtures_model_tests;Username=postgres;Password=postgres",
                npgsql => npgsql.UseNetTopologySuite());
            options.AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>());
        });

        return services.BuildServiceProvider().GetRequiredService<FixturesDbContext>();
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
