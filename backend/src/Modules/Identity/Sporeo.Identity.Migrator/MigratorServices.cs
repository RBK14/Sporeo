// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Identity.Infrastructure;

namespace Sporeo.Identity.Migrator;

/// <summary>
/// Composes the services of the Identity migrator.
/// </summary>
public static class MigratorServices
{
    /// <summary>
    /// Adds what <see cref="DependencyInjection.InitializeDatabaseAsync"/> needs: the stores
    /// (<see cref="DependencyInjection.AddPersistence"/>), the seed (<see cref="DependencyInjection.AddDatabaseSeed"/>)
    /// and the event bus without consumers (<see cref="DependencyInjection.AddEventBus"/>). The seed records the
    /// registration event of the development administrator in the outbox; the bus never starts here, so identity-api
    /// delivers it later.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">
    /// The application configuration containing the <c>identity-db</c> and <c>rabbitmq</c> connection strings and the
    /// <c>Identity:Seed</c> section.
    /// </param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddIdentityMigrator(
        this IServiceCollection services,
        IConfiguration configuration) =>
        services
            .AddPersistence(configuration)
            .AddDatabaseSeed(configuration)
            .AddEventBus(configuration);
}
