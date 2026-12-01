// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Application;

namespace Sporeo.Identity.Core;

/// <summary>
/// Registers Identity application services: MediatR handlers, pipeline behaviors and validators.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds MediatR handlers and validators from this assembly with the shared BuildingBlocks pipeline behaviors.
    /// Handlers return <c>Result</c> or <c>Result&lt;T&gt;</c>, because the validation behavior answers
    /// a failed validation with a failed result instead of an exception.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddCore(this IServiceCollection services)
    {
        services.AddBuildingBlocksMediatR(typeof(DependencyInjection).Assembly);

        return services;
    }
}
