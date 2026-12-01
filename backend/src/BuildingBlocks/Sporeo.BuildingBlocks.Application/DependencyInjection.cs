// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Reflection;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Application.Behaviors;

namespace Sporeo.BuildingBlocks.Application;

/// <summary>
/// Registers the MediatR pipeline shared by all modules.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers the MediatR handlers and the FluentValidation validators of an assembly together with the shared
    /// logging, validation and performance pipeline behaviors, in that order.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="assembly">The assembly that holds the handlers and validators of the module.</param>
    /// <param name="configure">
    /// Optional module-specific configuration, applied after the shared behaviors. Behaviors added here run after
    /// the shared ones, in the order they are added.
    /// </param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddBuildingBlocksMediatR(
        this IServiceCollection services,
        Assembly assembly,
        Action<MediatRServiceConfiguration>? configure = null)
    {
        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssembly(assembly);
            configuration.AddOpenBehavior(typeof(LoggingBehavior<,>));
            configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
            configuration.AddOpenBehavior(typeof(PerformanceBehavior<,>));
            configure?.Invoke(configuration);
        });

        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        return services;
    }
}
