// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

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
    /// <param name="configuration">The application configuration containing the <c>EventBus</c> section.</param>
    /// <exception cref="OptionsValidationException">Thrown when <c>EventBus:Outbox</c> is invalid.</exception>
    public static void AddEventBusOutbox<TDbContext>(
        this IBusRegistrationConfigurator bus,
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

        bus.AddEventBusOutbox<TDbContext>(outboxOptions);
    }

    /// <summary>
    /// Adds the Entity Framework outbox for <typeparamref name="TDbContext"/>, with publishing and sending outside
    /// consumers going through it (bus outbox) and the inbox keeping consumed messages for the configured window.
    /// The context must map the MassTransit entities (<c>AddTransactionalOutboxEntities</c>); consumers get the
    /// consumer outbox and inbox from <see cref="EventBusOutboxConsumerDefinition{TConsumer, TDbContext}"/>.
    /// </summary>
    /// <remarks>
    /// Every service keeps its outbox in PostgreSQL, so the outbox always locks its rows with the PostgreSQL
    /// statements (<c>FOR UPDATE</c>). A context on another engine would need its own lock statements here.
    /// </remarks>
    /// <typeparam name="TDbContext">The context that holds the outbox and inbox tables.</typeparam>
    /// <param name="bus">The bus registration to configure.</param>
    /// <param name="options">The validated outbox options.</param>
    public static void AddEventBusOutbox<TDbContext>(
        this IBusRegistrationConfigurator bus,
        EventBusOutboxOptions options)
        where TDbContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(bus);
        ArgumentNullException.ThrowIfNull(options);

        bus.AddEntityFrameworkOutbox<TDbContext>(outbox =>
        {
            outbox.UsePostgres();
            outbox.UseBusOutbox();

            // Must outlast the sender's retries: another service may send the same message again
            // tens of minutes later, and the inbox recognizes it only while its state is kept.
            outbox.DuplicateDetectionWindow = options.DuplicateDetectionWindow;
        });
    }
}
