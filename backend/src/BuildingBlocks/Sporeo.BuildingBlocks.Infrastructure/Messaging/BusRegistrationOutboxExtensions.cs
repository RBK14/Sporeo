using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;

namespace Sporeo.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// Registers the shared Entity Framework inbox and outbox on a bus.
/// </summary>
public static class BusRegistrationOutboxExtensions
{
    /// <summary>
    /// Adds the Entity Framework outbox of <typeparamref name="TDbContext"/> with the options of the
    /// <c>EventBus:Outbox</c> section, read and validated right away, because the outbox is configured while the bus
    /// is registered. The options are not registered as <c>IOptions</c>: the configuration is their only source, so a
    /// change made in code could not reach the outbox anyway.
    /// </summary>
    /// <remarks>
    /// The single composition of the standard outbox on the bus side: <c>AddBuildingBlocksEventBus&lt;TDbContext&gt;</c>
    /// only combines the bus, this method and the consumers, and a service that composes its bus itself, for example to
    /// share it with its endpoint tests, gets the same standard by calling it. New steps of the standard belong here,
    /// not in <c>AddBuildingBlocksEventBus&lt;TDbContext&gt;</c>.
    /// </remarks>
    /// <typeparam name="TDbContext">The context that holds the outbox and inbox tables.</typeparam>
    /// <param name="bus">The bus registration to configure.</param>
    /// <param name="database">The database engine of <typeparamref name="TDbContext"/>.</param>
    /// <param name="configuration">The application configuration containing the <c>EventBus</c> section.</param>
    /// <exception cref="OptionsValidationException">Thrown when <c>EventBus:Outbox</c> is invalid.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="database"/> is not a defined value.</exception>
    public static void AddEventBusOutbox<TDbContext>(
        this IBusRegistrationConfigurator bus,
        OutboxDatabase database,
        IConfiguration configuration)
        where TDbContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(bus);
        ArgumentNullException.ThrowIfNull(configuration);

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

        bus.AddEventBusOutbox<TDbContext>(database, outboxOptions);
    }

    /// <summary>
    /// Adds the Entity Framework outbox on <paramref name="database"/> for <typeparamref name="TDbContext"/>, with publishing and sending
    /// outside consumers going through it (bus outbox) and the inbox keeping consumed messages for the configured window.
    /// The context must map the MassTransit entities (<c>AddTransactionalOutboxEntities</c>); consumers get the
    /// consumer outbox and inbox from <see cref="EventBusOutboxConsumerDefinition{TConsumer, TDbContext}"/>.
    /// </summary>
    /// <typeparam name="TDbContext">The context that holds the outbox and inbox tables.</typeparam>
    /// <param name="bus">The bus registration to configure.</param>
    /// <param name="database">
    /// The database engine of <typeparamref name="TDbContext"/>, which decides the row lock statements of the outbox.
    /// </param>
    /// <param name="options">The validated outbox options.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="database"/> is not a defined value.</exception>
    public static void AddEventBusOutbox<TDbContext>(
        this IBusRegistrationConfigurator bus,
        OutboxDatabase database,
        EventBusOutboxOptions options)
        where TDbContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(bus);
        ArgumentNullException.ThrowIfNull(options);

        // Resolved before anything is registered, so an undefined value leaves the bus untouched.
        Action<IEntityFrameworkOutboxConfigurator> useDatabase = database switch
        {
            OutboxDatabase.SqlServer => outbox => outbox.UseSqlServer(),
            OutboxDatabase.Postgres => outbox => outbox.UsePostgres(),
            _ => throw new ArgumentOutOfRangeException(nameof(database), database, "The outbox database is not supported.")
        };

        bus.AddEntityFrameworkOutbox<TDbContext>(outbox =>
        {
            useDatabase(outbox);
            outbox.UseBusOutbox();

            // Must outlast the sender's retries: another service may send the same message again
            // tens of minutes later, and the inbox recognizes it only while its state is kept.
            outbox.DuplicateDetectionWindow = options.DuplicateDetectionWindow;
        });
    }
}
