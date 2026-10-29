using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.DomainEvents;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Dapper;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Interceptors;
using Sporeo.Fixtures.Application.Catalogs.Refresh;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Dashboard.Data;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Application.Sports.Data;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Leagues.Events;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.Events;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Fixtures.Infrastructure.Persistence.Reading;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing.Exceptions;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing.Interceptors;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing.Locking;
using Sporeo.Fixtures.Infrastructure.Persistence.Messaging;
using Sporeo.Fixtures.Infrastructure.Persistence.Reading.ReadStores;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing.Repositories;
using Sporeo.Fixtures.Infrastructure.Persistence.Seeding;
using Sporeo.Fixtures.Application.Abstractions;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing.Translation;

namespace Sporeo.Fixtures.Infrastructure.Persistence;

/// <summary>
/// Registers Fixtures persistence services with the dependency injection container.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds the minimal Fixtures database stack required for migrations and seeding
    /// (EF Core context, interceptors, the queues of the domain events, and seeder).
    /// </summary>
    /// <remarks>
    /// The context sends the domain events to the outbox of the event bus when it is saved, so every host that saves
    /// it, the migrator included, must also register the event bus with the outbox of <see cref="FixturesDbContext"/>.
    /// </remarks>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="configuration">The application configuration containing the connection string.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        TypedIdTypeHandlerRegistration.Register(FixtureId.FromValue);
        TypedIdTypeHandlerRegistration.Register(VenueId.FromValue);
        TypedIdTypeHandlerRegistration.Register(SportId.FromValue);
        TypedIdTypeHandlerRegistration.Register(LeagueId.FromValue);
        TypedIdTypeHandlerRegistration.Register(SeasonId.FromValue);

        services.AddSingleton<AuditableEntityInterceptor>();
        services.AddSingleton<VenueLocationInterceptor>();
        services.AddScoped<DomainEventOutboxInterceptor>();
        services.Configure<EventBusCommandRouteOptions>(routes =>
        {
            routes.Map<VenueCreatedDomainEvent>(FixturesDomainEventQueues.VenueCreated);
            routes.Map<VenueGeocodingRequestedDomainEvent>(FixturesDomainEventQueues.VenueGeocodingRequested);
            routes.Map<LeagueMonitoringEnabledDomainEvent>(FixturesDomainEventQueues.LeagueMonitoringEnabled);
            routes.Map<CatalogRefreshRequestedMessage>(FixturesDomainEventQueues.CatalogRefreshRequested);
        });
        services.AddScoped<FixturesDatabaseSeeder>();
        services.AddSqlServer(configuration);

        return services;
    }

    /// <summary>
    /// Adds the full Fixtures EF Core persistence layer, including repositories and catalog locks.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="configuration">The application configuration containing the connection string.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDatabase(configuration);
        services.AddSingleton<IDatabaseExceptionClassifier, SqlServerDatabaseExceptionClassifier>();
        services.AddOptions<CatalogLockOptions>()
            .Bind(configuration.GetSection(CatalogLockOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddScoped<ICatalogLock, SqlServerCatalogLock>();
        services.AddRepositories();

        return services;
    }

    private static IServiceCollection AddSqlServer(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("fixtures-db");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'fixtures-db' was not found.");
        }

        services.AddSingleton<ISqlConnectionFactory>(_ => new SqlConnectionFactory(connectionString));

        services.AddDbContext<FixturesDbContext>((sp, options) =>
        {
            options.AddInterceptors(
                sp.GetRequiredService<AuditableEntityInterceptor>(),
                sp.GetRequiredService<VenueLocationInterceptor>(),
                sp.GetRequiredService<DomainEventOutboxInterceptor>());

            options.ConfigureFixturesSqlServer(connectionString);
        });

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<FixturesDbContext>());

        return services;
    }

    private static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<IFixtureRepository, FixtureRepository>();
        services.AddScoped<IVenueRepository, VenueRepository>();
        services.AddScoped<ILeagueRepository, LeagueRepository>();
        services.AddScoped<ISeasonRepository, SeasonRepository>();
        services.AddScoped<ISportRepository, SportRepository>();
        services.AddScoped<IExternalProviderIdResolver, ExternalProviderIdResolver>();
        services.AddScoped<IFixtureReadStore, FixtureReadStore>();
        services.AddScoped<IVenueReadStore, VenueReadStore>();
        services.AddScoped<ILeagueReadStore, LeagueReadStore>();
        services.AddScoped<ISportReadStore, SportReadStore>();
        services.AddScoped<IFixtureAdminReadStore, FixtureAdminReadStore>();
        services.AddScoped<ILeagueAdminReadStore, LeagueAdminReadStore>();
        services.AddScoped<IVenueAdminReadStore, VenueAdminReadStore>();
        services.AddScoped<ISportAdminReadStore, SportAdminReadStore>();
        services.AddScoped<IDashboardAdminReadStore, DashboardAdminReadStore>();

        return services;
    }

    /// <summary>
    /// Applies pending EF Core migrations for the Fixtures database.
    /// </summary>
    /// <param name="serviceProvider">The root service provider.</param>
    /// <returns>A task that completes when migrations have been applied.</returns>
    public static async Task InitializeDatabaseAsync(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        try
        {
            var dbContext = services.GetRequiredService<FixturesDbContext>();
            await dbContext.Database.MigrateAsync();
        }
        catch (Exception ex)
        {
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseInitialization");
            logger.LogDatabaseMigrationError(ex);
            throw;
        }
    }

    /// <summary>
    /// Seeds the development catalog: the sports, the leagues with their current seasons and the monitored leagues.
    /// Only the migrator runs it, and only in Development; elsewhere the catalog is managed from the admin panel.
    /// Safe to run on every migrator run: it only adds what is missing.
    /// </summary>
    /// <param name="serviceProvider">The root service provider.</param>
    /// <returns>A task that completes when the seed has run.</returns>
    public static async Task SeedDevelopmentDataAsync(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        try
        {
            var seeder = services.GetRequiredService<FixturesDatabaseSeeder>();
            await seeder.SeedAsync();
        }
        catch (Exception ex)
        {
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseInitialization");
            logger.LogDatabaseMigrationError(ex);
            throw;
        }
    }
}
