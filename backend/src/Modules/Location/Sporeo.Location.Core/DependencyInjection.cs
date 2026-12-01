// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Application;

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
        services.AddBuildingBlocksMediatR(typeof(DependencyInjection).Assembly);

        return services;
    }
}
