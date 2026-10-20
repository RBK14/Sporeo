using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Application.Abstractions.Caching;
using Sporeo.BuildingBlocks.Application.Messaging.EventBus;
using Sporeo.BuildingBlocks.Infrastructure.Caching;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.EventBus;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Outbox.Abstractions;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Outbox.Processing;

namespace Sporeo.BuildingBlocks.Infrastructure;

/// <summary>
/// Registers shared infrastructure services: caching, the outbox and the event bus.
/// </summary>
public static class DependencyInjection
{
    // The tag of the bus health check. Without the "ready" tag of the service defaults, /health does not run it;
    // GET /health/bus of the service defaults selects this tag, so both values must stay the same.
    private const string BusHealthCheckTag = "masstransit";

    /// <summary>
    /// Adds Redis-backed distributed caching and the shared <see cref="ICacheService"/>.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="configuration">The application configuration containing the <c>redis</c> connection string.</param>
    /// <param name="instanceName">The key prefix that isolates the entries of one service, for example <c>fixtures-cache_</c>.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the <c>redis</c> connection string is missing or blank.</exception>
    public static IServiceCollection AddBuildingBlocksCaching(
        this IServiceCollection services,
        IConfiguration configuration,
        string instanceName)
    {
        var connectionString = configuration.GetConnectionString("redis");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'redis' was not found.");
        }

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = connectionString;
            options.InstanceName = instanceName;
        });

        services.AddSingleton<ICacheService, RedisCacheService>();

        return services;
    }

    /// <summary>
    /// Adds the shared outbox processor and MediatR dispatcher.
    /// Module-specific stores and event type registries must be registered separately.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddBuildingBlocksOutbox(this IServiceCollection services)
    {
        services.AddScoped<IOutboxMessageDispatcher, MediatROutboxMessageDispatcher>();
        services.AddScoped<IOutboxProcessor, OutboxProcessor>();

        return services;
    }

    /// <summary>
    /// Adds MassTransit over RabbitMQ, the shared retry options and <see cref="IEventBus"/>.
    /// Commands sent through <see cref="IEventBus"/> are routed by <see cref="EventBusCommandRouteOptions"/>.
    /// </summary>
    /// <remarks>
    /// Delayed redeliveries are scheduled through the RabbitMQ delayed message exchange,
    /// so the broker needs the <c>rabbitmq_delayed_message_exchange</c> plugin.
    /// The bus health check is left out of readiness (<c>/health</c>), so a broker outage does not take the service
    /// out of rotation; it stays registered under the <c>masstransit</c> tag and is reported by <c>GET /health/bus</c>.
    /// </remarks>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="configuration">The application configuration containing the <c>rabbitmq</c> connection string.</param>
    /// <param name="endpointPrefix">
    /// The prefix of the queues named after consumers, for example <c>fixtures</c>, so services subscribing to the same
    /// event get queues of their own.
    /// </param>
    /// <param name="configureBus">Optional registration of the module's consumers, outbox and endpoints.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the <c>rabbitmq</c> connection string is missing or blank.</exception>
    public static IServiceCollection AddBuildingBlocksEventBus(
        this IServiceCollection services,
        IConfiguration configuration,
        string endpointPrefix,
        Action<IBusRegistrationConfigurator>? configureBus = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(endpointPrefix);

        var connectionString = configuration.GetConnectionString("rabbitmq");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'rabbitmq' was not found.");
        }

        services.AddOptions<EventBusRetryOptions>()
            .Bind(configuration.GetSection(EventBusRetryOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => options.ImmediateMinInterval <= options.ImmediateMaxInterval
                           && options.RedeliveryMinInterval <= options.RedeliveryMaxInterval,
                "EventBus:Retry minimum intervals must not exceed the maximum intervals.")
            .ValidateOnStart();

        services.AddMassTransit(bus =>
        {
            bus.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter(endpointPrefix, includeNamespace: false));

            // A broker outage must not take a service out of rotation: outboxes keep the outgoing messages and
            // consumers resume once the bus reconnects. MassTransit tags the check "ready" and "masstransit" only
            // while no tags are set, so setting its own tag alone keeps it out of readiness.
            bus.ConfigureHealthCheckOptions(options =>
            {
                options.Tags.Clear();
                options.Tags.Add(BusHealthCheckTag);
            });

            configureBus?.Invoke(bus);

            bus.UsingRabbitMq((context, rabbitMq) =>
            {
                rabbitMq.Host(new Uri(connectionString));
                rabbitMq.UseDelayedMessageScheduler();
                rabbitMq.ConfigureEndpoints(context);
            });
        });

        services.AddScoped<IEventBus, MassTransitEventBus>();

        return services;
    }

    /// <summary>
    /// Adds the standard event bus: MassTransit over RabbitMQ with the Entity Framework outbox and inbox of
    /// <typeparamref name="TDbContext"/>. <see cref="IEventBus"/> then adds every message to the outbox of the context
    /// in the same scope, which must be saved for the message to be delivered.
    /// </summary>
    /// <remarks>
    /// The consumers are registered apart from the outbox: a host that only publishes, such as <c>--migrate</c>,
    /// passes none and needs none of their dependencies. Register them with
    /// <see cref="EventBusOutboxConsumerDefinition{TConsumer, TDbContext}"/>, so they get the consumer outbox and inbox.
    /// The outbox options are needed while the bus is registered, so they are read and validated here.
    /// </remarks>
    /// <typeparam name="TDbContext">The context that holds the outbox and inbox tables.</typeparam>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="configuration">
    /// The application configuration containing the <c>rabbitmq</c> connection string and the <c>EventBus</c> section.
    /// </param>
    /// <param name="endpointPrefix">The prefix of the queues named after consumers.</param>
    /// <param name="configureConsumers">Optional registration of the consumers; without it the bus only publishes.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the <c>rabbitmq</c> connection string is missing or blank.</exception>
    /// <exception cref="OptionsValidationException">Thrown when <c>EventBus:Outbox</c> is invalid.</exception>
    public static IServiceCollection AddBuildingBlocksEventBus<TDbContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        string endpointPrefix,
        Action<IBusRegistrationConfigurator>? configureConsumers = null)
        where TDbContext : DbContext
    {
        var outboxSection = configuration.GetSection(EventBusOutboxOptions.SectionName);
        var outboxOptions = outboxSection.Get<EventBusOutboxOptions>() ?? new EventBusOutboxOptions();
        var retryOptions = configuration.GetSection(EventBusRetryOptions.SectionName).Get<EventBusRetryOptions>()
                           ?? new EventBusRetryOptions();

        var validation = EventBusOutboxOptionsValidator.Validate(outboxOptions, retryOptions);
        if (validation.Failed)
        {
            throw new OptionsValidationException(
                Options.DefaultName,
                typeof(EventBusOutboxOptions),
                validation.Failures);
        }

        services.AddOptions<EventBusOutboxOptions>()
            .Bind(outboxSection)
            .ValidateOnStart();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<EventBusOutboxOptions>, EventBusOutboxOptionsValidator>());

        return services.AddBuildingBlocksEventBus(configuration, endpointPrefix, bus =>
        {
            bus.AddEventBusOutbox<TDbContext>(outboxOptions);
            configureConsumers?.Invoke(bus);
        });
    }
}
