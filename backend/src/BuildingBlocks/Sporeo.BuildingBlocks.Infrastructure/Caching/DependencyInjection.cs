using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Application.Abstractions.Caching;

namespace Sporeo.BuildingBlocks.Infrastructure.Caching;

/// <summary>
/// Registers shared caching infrastructure services.
/// </summary>
public static class DependencyInjection
{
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
}
