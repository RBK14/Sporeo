// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Sporeo.Location.Infrastructure.Persistence;

/// <summary>
/// EF Core database context for the Location service.
/// Holds only the MassTransit inbox and outbox, which make consuming a geocoding command and publishing its outcome
/// a single transaction.
/// </summary>
public sealed class LocationDbContext(DbContextOptions<LocationDbContext> options) : DbContext(options)
{
    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.AddTransactionalOutboxEntities();
    }
}
