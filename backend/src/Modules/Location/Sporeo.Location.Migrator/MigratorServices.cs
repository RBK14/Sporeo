// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Location.Infrastructure;

namespace Sporeo.Location.Migrator;

/// <summary>
/// Composes the services of the Location migrator.
/// </summary>
public static class MigratorServices
{
    /// <summary>
    /// Adds what <see cref="DependencyInjection.InitializeDatabaseAsync"/> needs: the Location database alone. The
    /// migrations seed nothing that publishes events, so there is no event bus.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration containing the <c>location-db</c> connection string.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddLocationMigrator(
        this IServiceCollection services,
        IConfiguration configuration) =>
        services.AddDatabase(configuration);
}
