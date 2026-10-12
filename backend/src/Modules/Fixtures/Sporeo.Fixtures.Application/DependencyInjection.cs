using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Application.Behaviors;
using Sporeo.Fixtures.Application.Common.Deletion;
using Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatch;
using Sporeo.Fixtures.Application.Fixtures.Common;
using Sporeo.Fixtures.Application.Leagues.Common;
using Sporeo.Fixtures.Application.Seasons.Common;

namespace Sporeo.Fixtures.Application;

/// <summary>
/// Registers Fixtures application-layer services, including MediatR and pipeline behaviors.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds MediatR handlers from this assembly and the shared BuildingBlocks pipeline behaviors.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
            configuration.AddOpenBehavior(typeof(LoggingBehavior<,>));
            configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
            configuration.AddOpenBehavior(typeof(PerformanceBehavior<,>));
            // QueryCachingBehavior is kept in BuildingBlocks but disabled until a query implements ICachedQuery.
            // configuration.AddOpenBehavior(typeof(QueryCachingBehavior<,>));
            // Transaction must wrap Commit so SaveChanges runs inside the explicit transaction.
            configuration.AddOpenBehavior(typeof(TransactionBehavior<,>));
            configuration.AddOpenBehavior(typeof(CommitBehavior<,>));
        });

        services.AddValidatorsFromAssembly(
            typeof(DependencyInjection).Assembly,
            includeInternalTypes: true);

        services.AddTransient<SyncChunkIsolationExecutor>();
        services.AddScoped<CatalogDeletionCascade>();
        services.AddScoped<FixtureLock>();
        services.AddScoped<LeagueLock>();
        services.AddScoped<CurrentSeasonSwitch>();

        return services;
    }
}
