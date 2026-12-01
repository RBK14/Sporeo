// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Infrastructure;
using Sporeo.BuildingBlocks.Infrastructure.Messaging;
using Sporeo.Fixtures.Infrastructure.Persistence;
using Sporeo.Fixtures.Infrastructure.Persistence.Messaging;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;

namespace Sporeo.Fixtures.Migrator;

/// <summary>
/// Composes the services of the Fixtures migrator.
/// </summary>
public static class MigratorServices
{
    /// <summary>
    /// Adds what <see cref="DatabaseInitializer.InitializeAsync"/> needs: the Fixtures database and the event bus
    /// without consumers. In Development the seeder saves the monitored leagues, whose events go to the outbox; the bus
    /// never starts here, so fixtures-api and fixtures-worker deliver them.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">
    /// The application configuration containing the <c>fixtures-db</c> and <c>rabbitmq</c> connection strings. The
    /// <c>quartz-db</c> connection string is read when the Quartz schema is initialized.
    /// </param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddFixturesMigrator(
        this IServiceCollection services,
        IConfiguration configuration) =>
        services
            .AddDatabase(configuration)
            .AddBuildingBlocksEventBus<FixturesDbContext>(configuration, FixturesDomainEventQueues.EndpointPrefix);
}
