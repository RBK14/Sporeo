// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Sporeo.BuildingBlocks.Infrastructure.Tests.Messaging;

/// <summary>
/// A context with only the MassTransit inbox and outbox, as a service would map them. Most tests only build the
/// registrations and the outbox statements and never open the connection string; the RabbitMQ tests also use it
/// against a real database.
/// Every test configures it with <c>UsePostgres</c>: MassTransit caches the outbox lock statements per entity for
/// the whole process, so a test with other names would decide the statements the other tests see.
/// </summary>
public sealed class TestOutboxDbContext(DbContextOptions<TestOutboxDbContext> options) : DbContext(options)
{
    public const string ConnectionString = "Host=localhost;Database=outbox;Username=postgres;Password=postgres";

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.AddTransactionalOutboxEntities();
    }
}
