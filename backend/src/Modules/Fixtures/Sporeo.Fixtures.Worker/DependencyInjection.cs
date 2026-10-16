using MassTransit;
using Microsoft.Extensions.Options;
using Quartz;
using Sporeo.BuildingBlocks.Infrastructure;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.EventBus;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.EventBus.Configuration;
using Sporeo.Fixtures.Worker.Configuration;
using Sporeo.Fixtures.Worker.Jobs.Fixtures;
using Sporeo.Fixtures.Worker.Jobs.Outbox;
using Sporeo.Fixtures.Worker.Messaging.EventBus.Venues;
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
    public const string EventBusEndpointPrefix = "fixtures";

    private const string SyncJobsGroup = "SyncJobs";
    private const string OutboxGroup = "Outbox";

    /// <summary>
    /// Binds and validates Worker configuration options.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddWorkerConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IValidateOptions<WorkerOptions>, WorkerOptionsValidator>();

        services.AddOptions<WorkerOptions>()
            .Bind(configuration.GetSection(WorkerOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    /// <summary>
    /// Registers the event bus: the geocoding command sent to the Location service and the consumers
    /// of its outcome.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration containing the <c>rabbitmq</c> connection string.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddWorkerEventBus(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<EventBusCommandRouteOptions>(
            routes => routes.Map<GeocodeVenueIntegrationCommand>(LocationQueues.GeocodeVenue));

        services.AddBuildingBlocksEventBus(configuration, EventBusEndpointPrefix, bus =>
        {
            bus.AddConsumer<VenueGeocodedConsumer, EventBusConsumerDefinition<VenueGeocodedConsumer>>();
            bus.AddConsumer<VenueGeocodingFailedConsumer, EventBusConsumerDefinition<VenueGeocodingFailedConsumer>>();
            bus.AddConsumer<GeocodeVenueFaultConsumer, EventBusConsumerDefinition<GeocodeVenueFaultConsumer>>();
        });

        return services;
    }

    /// <summary>
    /// Registers Quartz with a persistent SQL Server store, clustering, outbox processing,
    /// and one durable sync job/trigger per configured <see cref="WorkerOptions"/>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddWorkerServices(this IServiceCollection services, IConfiguration configuration)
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

            var outboxJobKey = new JobKey(nameof(OutboxProcessorJob), OutboxGroup);
            q.AddJob<OutboxProcessorJob>(opts => opts.WithIdentity(outboxJobKey));
            q.AddTrigger(opts => opts
                .ForJob(outboxJobKey)
                .WithIdentity($"{nameof(OutboxProcessorJob)}-trigger", OutboxGroup)
                .WithSimpleSchedule(schedule => schedule.WithInterval(TimeSpan.FromSeconds(10)).RepeatForever()));
        });

        services.AddQuartzHostedService(options =>
        {
            options.WaitForJobsToComplete = true;
            options.AwaitApplicationStarted = true;
        });

        return services;
    }
}
