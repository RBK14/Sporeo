using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Application.Behaviors;
using Sporeo.BuildingBlocks.Application.Messaging.DomainEvents;
using Sporeo.Fixtures.Application.Catalogs.Refresh;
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
    /// <param name="includeDomainEventHandlers">
    /// Whether to register the handlers of domain events. They are invoked only by the consumers of the domain
    /// event queues, so only the host that runs them registers them.
    /// </param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddApplication(
        this IServiceCollection services,
        bool includeDomainEventHandlers = false)
    {
        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
            configuration.TypeEvaluator = type => includeDomainEventHandlers || !IsDomainEventHandler(type);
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

    /// <summary>
    /// Adds <see cref="ICatalogRefresher"/>. It calls the external provider, so only the worker registers it: the
    /// API resolves every service it registers, and has no provider client.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddCatalogRefresh(this IServiceCollection services)
    {
        services.AddTransient<ICatalogRefresher, CatalogRefresher>();

        return services;
    }

    private static bool IsDomainEventHandler(Type type) =>
        type.GetInterfaces().Any(contract =>
            contract.IsGenericType
            && contract.GetGenericTypeDefinition() == typeof(INotificationHandler<>)
            && contract.GenericTypeArguments[0].IsGenericType
            && contract.GenericTypeArguments[0].GetGenericTypeDefinition() == typeof(DomainEventNotification<>));
}
