using MassTransit;
using Microsoft.Extensions.Options;
using Quartz;
using Sporeo.BuildingBlocks.Infrastructure;
using Sporeo.BuildingBlocks.Infrastructure.Messaging;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.DomainEvents;
using Sporeo.Fixtures.Domain.Leagues.Events;
using Sporeo.Fixtures.Domain.Venues.Events;
using Sporeo.Fixtures.Infrastructure.Persistence.Messaging;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using Sporeo.Fixtures.Worker.Configuration;
using Sporeo.Fixtures.Worker.Jobs.Catalogs;
using Sporeo.Fixtures.Worker.Jobs.Fixtures;
using Sporeo.Fixtures.Worker.Messaging.Catalogs;
using Sporeo.Fixtures.Worker.Messaging.Leagues;
using Sporeo.Fixtures.Worker.Messaging.Venues;
using Sporeo.Location.Messaging.Contracts;
using Sporeo.Location.Messaging.Contracts.Commands;

namespace Sporeo.Fixtures.Worker;

/// <summary>
/// Registers Worker configuration, the event bus and Quartz scheduling services.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// The prefix of the Fixtures queues named after consumers.
    /// </summary>
    public const string EventBusEndpointPrefix = FixturesDomainEventQueues.EndpointPrefix;

    private const string SyncJobsGroup = "SyncJobs";

    /// <summary>
    /// Binds and validates Worker configuration options.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IValidateOptions<WorkerOptions>, WorkerOptionsValidator>();

        services.AddOptions<WorkerOptions>()
            .Bind(configuration.GetSection(WorkerOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    /// <summary>
    /// Registers the standard event bus on the outbox of <see cref="FixturesDbContext"/>: the consumers of the domain
    /// events, the geocoding command sent to the Location service and the consumers of its outcome.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">
    /// The application configuration containing the <c>rabbitmq</c> connection string and the <c>EventBus</c> section.
    /// </param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddEventBus(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<EventBusCommandRouteOptions>(MapCommandRoutes);

        services.AddBuildingBlocksEventBus<FixturesDbContext>(configuration, OutboxDatabase.SqlServer, EventBusEndpointPrefix, ConfigureBus);

        return services;
    }

    /// <summary>
    /// Registers the consumers of the Fixtures bus. This is the only composition of them: the host and the endpoint
    /// tests both use it.
    /// </summary>
    /// <param name="bus">The bus registration being configured.</param>
    internal static void ConfigureBus(IBusRegistrationConfigurator bus)
    {
        bus.AddConsumer<DomainEventConsumer<VenueCreatedDomainEvent>, VenueCreatedConsumerDefinition>();
        bus.AddConsumer<DomainEventConsumer<VenueGeocodingRequestedDomainEvent>, VenueGeocodingRequestedConsumerDefinition>();
        bus.AddConsumer<DomainEventConsumer<LeagueMonitoringEnabledDomainEvent>, LeagueMonitoringEnabledConsumerDefinition>();
        bus.AddConsumer<CatalogRefreshRequestedConsumer, CatalogRefreshRequestedConsumerDefinition>();

        bus.AddConsumer<VenueGeocodedConsumer, EventBusOutboxConsumerDefinition<VenueGeocodedConsumer, FixturesDbContext>>();
        bus.AddConsumer<VenueGeocodingFailedConsumer, EventBusOutboxConsumerDefinition<VenueGeocodingFailedConsumer, FixturesDbContext>>();
        bus.AddConsumer<GeocodeVenueFaultConsumer, EventBusOutboxConsumerDefinition<GeocodeVenueFaultConsumer, FixturesDbContext>>();
    }

    /// <summary>
    /// Maps the commands the worker sends to the queues of the services that own them.
    /// </summary>
    /// <param name="routes">The routes being configured.</param>
    internal static void MapCommandRoutes(EventBusCommandRouteOptions routes) =>
        routes.Map<GeocodeVenueIntegrationCommand>(LocationQueues.GeocodeVenue);

    /// <summary>
    /// Registers Quartz with a persistent SQL Server store, clustering,
    /// and one durable sync job/trigger per configured <see cref="WorkerOptions"/>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddServices(this IServiceCollection services, IConfiguration configuration)
    {
        var quartzConnectionString = configuration.GetConnectionString("quartz-db");
        if (string.IsNullOrWhiteSpace(quartzConnectionString))
        {
            throw new InvalidOperationException("Connection string 'quartz-db' was not found.");
        }

        var workerOptions = configuration.GetSection(WorkerOptions.SectionName).Get<WorkerOptions>()
                            ?? new WorkerOptions();

        services.AddQuartz(q =>
        {
            q.UseDefaultThreadPool(tp => { tp.MaxConcurrency = 10; });

            q.UsePersistentStore(store =>
            {
                store.UseSqlServer(quartzConnectionString);
                store.UseSystemTextJsonSerializer();
                // Sporeo.Fixtures.Migrator owns the schema; validation refuses to start on a schema it has not
                // brought up to date. CreateIfMissing is not an option: it never adds columns to existing tables.
                store.ConfigureStore(options => options.SchemaProvisioning = SchemaProvisioning.Validate);
                store.UseClustering(c =>
                {
                    c.CheckinMisfireThreshold = TimeSpan.FromSeconds(20);
                    c.CheckinInterval = TimeSpan.FromSeconds(10);
                });
            });

            var dispatcherJobKey = new JobKey(nameof(SyncDispatcherJob), SyncJobsGroup);
            q.AddJob<SyncDispatcherJob>(opts => opts.WithIdentity(dispatcherJobKey).StoreDurably());
            q.AddTrigger(opts => opts
                .ForJob(dispatcherJobKey)
                .WithIdentity($"{nameof(SyncDispatcherJob)}-trigger", SyncJobsGroup)
                .WithCronSchedule(workerOptions.DispatcherCron));

            var shortTermJobKey = new JobKey(nameof(ShortTermSyncJob), SyncJobsGroup);
            q.AddJob<ShortTermSyncJob>(opts => opts.WithIdentity(shortTermJobKey).StoreDurably());

            var longTermJobKey = new JobKey(nameof(LongTermSyncJob), SyncJobsGroup);
            q.AddJob<LongTermSyncJob>(opts => opts.WithIdentity(longTermJobKey).StoreDurably());
            q.AddTrigger(opts => opts
                .ForJob(longTermJobKey)
                .WithIdentity($"{nameof(LongTermSyncJob)}-trigger", SyncJobsGroup)
                .WithCronSchedule(workerOptions.LongTermSyncCron));

            q.AddJob<CatalogRefreshJob>(opts => opts.WithIdentity(CatalogRefreshJob.Key).StoreDurably());
            q.AddTrigger(opts => opts
                .ForJob(CatalogRefreshJob.Key)
                .WithIdentity($"{nameof(CatalogRefreshJob)}-trigger", CatalogRefreshJob.Key.Group)
                .WithCronSchedule(workerOptions.CatalogRefreshCron));
        });

        services.AddQuartzHostedService(options =>
        {
            options.WaitForJobsToComplete = true;
            options.AwaitApplicationStarted = true;
        });

        services.AddHostedService<CatalogWarmupService>();

        return services;
    }
}
