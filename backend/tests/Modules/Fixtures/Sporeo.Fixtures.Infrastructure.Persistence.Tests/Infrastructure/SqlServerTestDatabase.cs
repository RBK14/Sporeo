using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Infrastructure;
using Sporeo.BuildingBlocks.Infrastructure.Messaging;
using Sporeo.Fixtures.Application;
using Sporeo.Fixtures.Infrastructure.Persistence;
using Sporeo.Fixtures.Infrastructure.Persistence.Messaging;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using SharedDatabase = Sporeo.Testing.SqlServer.SqlServerTestDatabase;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

/// <summary>
/// Fixtures-specific setup on top of the shared <see cref="SharedDatabase"/>: a migrated database behind
/// the persistence services and the publishing outbox of the event bus, as the API composes them.
/// </summary>
/// <remarks>
/// The bus is never started, so the RabbitMQ connection string is only a placeholder; the domain events stay in the
/// MassTransit outbox tables, where the tests read them.
/// </remarks>
internal static class SqlServerTestDatabase
{
    public static string CreateConnectionString(string databaseName) =>
        SharedDatabase.CreateConnectionString(databaseName);

    public static async Task<ServiceProvider> CreateInitializedProviderAsync(
        string databaseName,
        IReadOnlyDictionary<string, string?>? settings = null)
    {
        await SharedDatabase.EnsureAvailableAsync();
        await SharedDatabase.RecreateDatabaseAsync(databaseName);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:fixtures-db"] = CreateConnectionString(databaseName),
                ["ConnectionStrings:rabbitmq"] = "amqp://guest:guest@localhost:5672"
            })
            .AddInMemoryCollection(settings ?? new Dictionary<string, string?>())
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication();
        services.AddPersistence(configuration);
        services.AddBuildingBlocksEventBus<FixturesDbContext>(configuration, OutboxDatabase.SqlServer, FixturesDomainEventQueues.EndpointPrefix);

        var provider = services.BuildServiceProvider();
        await provider.InitializeDatabaseAsync();
        return provider;
    }
}
