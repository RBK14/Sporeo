// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Testcontainers.RabbitMq;

namespace Sporeo.Testing.RabbitMq;

/// <summary>
/// Gives tests a real RabbitMQ broker on one container per test process, started on first use in Docker.
/// </summary>
/// <remarks>
/// The container runs the same image as the AppHost, <c>masstransit/rabbitmq</c>, which ships the
/// <c>rabbitmq_delayed_message_exchange</c> plugin that the delayed redeliveries of the event bus rely on.
/// Tests that share the broker keep apart by their endpoint prefix and message types, because the queues and
/// exchanges are not removed between tests.
/// </remarks>
public static class RabbitMqTestBroker
{
    private const string Image = "masstransit/rabbitmq:4.3";

    // The container is never disposed here: the Testcontainers resource reaper removes it when the test process exits.
    private static readonly Lazy<Task<RabbitMqContainer>> Container =
        new(StartContainerAsync, LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>
    /// The name of the connection string the event bus reads (<c>ConnectionStrings:rabbitmq</c>).
    /// </summary>
    public const string ConnectionStringName = "rabbitmq";

    /// <summary>
    /// The configuration key of the connection string, for an in-memory configuration of a test.
    /// </summary>
    public const string ConnectionStringKey = "ConnectionStrings:" + ConnectionStringName;

    /// <summary>
    /// Starts the shared container on first call and fails with a clear message when Docker is not running.
    /// </summary>
    public static Task EnsureAvailableAsync() => Container.Value;

    /// <summary>
    /// Starts the shared container on first call and returns its AMQP connection string, in the
    /// <c>amqp://user:password@host:port/</c> form of the <c>rabbitmq</c> connection string that
    /// <c>AddBuildingBlocksEventBus</c> reads as a <see cref="Uri"/>.
    /// </summary>
    /// <returns>The AMQP connection string of the broker.</returns>
    public static async Task<string> GetConnectionStringAsync()
    {
        var container = await Container.Value;

        return container.GetConnectionString();
    }

    private static async Task<RabbitMqContainer> StartContainerAsync()
    {
        var container = new RabbitMqBuilder(Image).Build();

        try
        {
            await container.StartAsync();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Docker is required for these tests: the RabbitMQ container ({Image}) could not be started.", ex);
        }

        return container;
    }
}
