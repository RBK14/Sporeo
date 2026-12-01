// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.Configuration;

namespace Sporeo.BuildingBlocks.Infrastructure;

/// <summary>
/// Reads the connection strings a service cannot start without.
/// </summary>
public static class ConnectionStringConfigurationExtensions
{
    /// <summary>
    /// Returns the connection string <paramref name="name"/> from the <c>ConnectionStrings</c> section, failing at
    /// registration rather than at the first connection when it is missing, so a misconfigured host does not start.
    /// </summary>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="name">The name of the connection string, for example <c>location-db</c>.</param>
    /// <returns>The connection string, never blank.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the connection string is missing or blank.</exception>
    public static string GetRequiredConnectionString(this IConfiguration configuration, string name)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var connectionString = configuration.GetConnectionString(name);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException($"Connection string '{name}' was not found.");
        }

        return connectionString;
    }
}
