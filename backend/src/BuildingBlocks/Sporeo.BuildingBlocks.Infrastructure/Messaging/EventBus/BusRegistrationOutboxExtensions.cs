using MassTransit;
using Microsoft.EntityFrameworkCore;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;

namespace Sporeo.BuildingBlocks.Infrastructure.Messaging.EventBus;

/// <summary>
/// Registers the shared Entity Framework inbox and outbox on a bus.
/// </summary>
public static class BusRegistrationOutboxExtensions
{
    /// <summary>
    /// Adds the Entity Framework outbox on SQL Server for <typeparamref name="TDbContext"/>, with publishing and sending
    /// outside consumers going through it (bus outbox) and the inbox keeping consumed messages for the configured window.
    /// The context must map the MassTransit entities (<c>AddTransactionalOutboxEntities</c>); consumers get the
    /// consumer outbox and inbox from <see cref="EventBusOutboxConsumerDefinition{TConsumer, TDbContext}"/>.
    /// </summary>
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
            outbox.UseSqlServer();
            outbox.UseBusOutbox();

            // Must outlast the sender's retries: another service may send the same message again
            // tens of minutes later, and the inbox recognizes it only while its state is kept.
            outbox.DuplicateDetectionWindow = options.DuplicateDetectionWindow;
        });
    }
}
