// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.EntityFrameworkCore;
using Sporeo.BuildingBlocks.Domain.Events;

namespace Sporeo.BuildingBlocks.Infrastructure.Persistence.DomainEvents;

/// <summary>
/// Model configuration for entities that collect domain events.
/// </summary>
public static class DomainEventModelBuilderExtensions
{
    /// <summary>
    /// Ignores the in-memory domain-event collection for all entities implementing <see cref="IHasDomainEvents"/>.
    /// </summary>
    public static ModelBuilder IgnoreDomainEvents(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(IHasDomainEvents).IsAssignableFrom(entityType.ClrType))
                modelBuilder.Entity(entityType.ClrType).Ignore(nameof(IHasDomainEvents.DomainEvents));
        }

        return modelBuilder;
    }
}
