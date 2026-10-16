using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Application.Behaviors;

namespace Sporeo.Location.Core;

/// <summary>
/// Registers Location application services: MediatR handlers, pipeline behaviors and validators.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds MediatR handlers and validators from this assembly with the shared BuildingBlocks pipeline behaviors.
    /// The transaction and commit behaviors are left out: Location queries do not use a unit of work.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddCore(this IServiceCollection services)
    {
        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
            configuration.AddOpenBehavior(typeof(LoggingBehavior<,>));
            configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
            configuration.AddOpenBehavior(typeof(PerformanceBehavior<,>));
        });

        services.AddValidatorsFromAssembly(
            typeof(DependencyInjection).Assembly,
            includeInternalTypes: true);

        return services;
    }
}
