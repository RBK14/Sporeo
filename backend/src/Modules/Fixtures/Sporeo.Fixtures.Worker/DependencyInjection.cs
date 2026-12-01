// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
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
/// Registers the Worker options, the event bus and Quartz scheduling services.
/// </summary>
public static class DependencyInjection
{
    private const string SyncJobsGroup = "SyncJobs";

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

        services.AddBuildingBlocksEventBus<FixturesDbContext>(configuration, FixturesDomainEventQueues.EndpointPrefix, ConfigureBus);

        return services;
    }

    /// <summary>
    /// Registers the consumers of the Fixtures bus. This is the only composition of them: the host and the endpoint
    /// tests both use it.
    /// </summary>
    /// <param name="bus">The bus registration being configured.</param>
    internal static void ConfigureBus(IBusRegistrationConfigurator bus)
    {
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
    /// Registers Quartz with a persistent PostgreSQL store, clustering,
    /// and one durable sync job/trigger per configured <see cref="WorkerOptions"/>. The options are bound and the
    /// cron expressions validated at startup.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddServices(this IServiceCollection services, IConfiguration configuration)
    {
        var workerSection = configuration.GetSection(WorkerOptions.SectionName);

        services.AddOptions<WorkerOptions>()
            .Bind(workerSection)
            .Validate(o => IsCron(o.DispatcherCron), $"{nameof(WorkerOptions.DispatcherCron)} must be a valid cron expression.")
            .Validate(o => IsCron(o.LongTermSyncCron), $"{nameof(WorkerOptions.LongTermSyncCron)} must be a valid cron expression.")
            .Validate(o => IsCron(o.CatalogRefreshCron), $"{nameof(WorkerOptions.CatalogRefreshCron)} must be a valid cron expression.")
            .Validate(o => o.SchedulerIdleWaitTime >= TimeSpan.FromSeconds(1), $"{nameof(WorkerOptions.SchedulerIdleWaitTime)} must be at least one second.")
            .ValidateOnStart();

        var quartzConnectionString = configuration.GetRequiredConnectionString("quartz-db");

        var workerOptions = workerSection.Get<WorkerOptions>() ?? new WorkerOptions();

        services.AddQuartz(q =>
        {
            q.UseDefaultThreadPool(tp => { tp.MaxConcurrency = 10; });
            q.ConfigureScheduler(scheduler => scheduler.IdleWaitTime = workerOptions.SchedulerIdleWaitTime);

            q.UsePersistentStore(store =>
            {
                store.UsePostgres(quartzConnectionString);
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

            void AddCronJob<TJob>(JobKey key, string cron) where TJob : IJob
            {
                q.AddJob<TJob>(opts => opts.WithIdentity(key).StoreDurably());
                q.AddTrigger(opts => opts
                    .ForJob(key)
                    .WithIdentity($"{key.Name}-trigger", key.Group)
                    .WithCronSchedule(cron));
            }

            AddCronJob<SyncDispatcherJob>(new JobKey(nameof(SyncDispatcherJob), SyncJobsGroup), workerOptions.DispatcherCron);
            q.AddJob<ShortTermSyncJob>(opts => opts.WithIdentity(ShortTermSyncJob.Key).StoreDurably());
            AddCronJob<LongTermSyncJob>(new JobKey(nameof(LongTermSyncJob), SyncJobsGroup), workerOptions.LongTermSyncCron);
            AddCronJob<CatalogRefreshJob>(CatalogRefreshJob.Key, workerOptions.CatalogRefreshCron);
        });

        services.AddQuartzHostedService(options =>
        {
            options.WaitForJobsToComplete = true;
            options.AwaitApplicationStarted = true;
        });

        services.AddHostedService<CatalogWarmupService>();

        return services;
    }

    private static bool IsCron(string? value) => !string.IsNullOrWhiteSpace(value) && CronExpression.TryParse(value, out _);
}
