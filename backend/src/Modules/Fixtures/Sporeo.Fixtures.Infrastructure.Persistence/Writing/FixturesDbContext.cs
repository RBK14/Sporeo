// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
using MassTransit.EntityFrameworkCoreIntegration;
using Microsoft.EntityFrameworkCore;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.BuildingBlocks.Domain.Events;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Conversions;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.DomainEvents;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.QueryFilters;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Venues;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing;

/// <summary>
/// EF Core database context for the Fixtures bounded context.
/// Implements <see cref="IUnitOfWork"/> and maps the MassTransit outbox and inbox, so the pending domain events are
/// sent to the outbox in the same SaveChanges transaction as aggregate changes.
/// </summary>
public class FixturesDbContext : DbContext, IUnitOfWork
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FixturesDbContext"/> class.
    /// </summary>
    public FixturesDbContext(DbContextOptions<FixturesDbContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// Gets the set of fixtures.
    /// </summary>
    public DbSet<Fixture> Fixtures { get; set; } = null!;

    /// <summary>
    /// Gets the set of venues.
    /// </summary>
    public DbSet<Venue> Venues { get; set; } = null!;

    /// <summary>
    /// Gets the set of leagues.
    /// </summary>
    public DbSet<League> Leagues { get; set; } = null!;

    /// <summary>
    /// Gets the set of seasons.
    /// </summary>
    public DbSet<Season> Seasons { get; set; } = null!;

    /// <summary>
    /// Gets the set of sports.
    /// </summary>
    public DbSet<Sport> Sports { get; set; } = null!;

    /// <inheritdoc />
    public Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        Func<TResult, bool> shouldCommit,
        CancellationToken cancellationToken = default)
    {
        if (Database.CurrentTransaction is not null)
            return JoinTransactionAsync(operation, shouldCommit, cancellationToken);

        if (!Database.IsRelational())
            return operation(cancellationToken);

        // Retry-on-failure is enabled, so a user-initiated transaction must run through the execution strategy.
        var attempt = 0;
        return Database.CreateExecutionStrategy().ExecuteAsync(
            async ct =>
            {
                // A retried attempt must not see entities tracked by the failed one.
                if (attempt++ > 0)
                    ChangeTracker.Clear();

                await using var transaction = await Database.BeginTransactionAsync(ct);
                var result = await operation(ct);

                if (shouldCommit(result))
                    await transaction.CommitAsync(ct);
                else
                    await transaction.RollbackAsync(ct);

                return result;
            },
            cancellationToken);
    }

    /// <inheritdoc />
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        // PostgreSQL keeps only the instant, so every offset is stored in UTC instead of failing on a local one.
        configurationBuilder.UseUtcDateTimeOffsets();
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // The geography column of the venues and its GiST index need PostGIS.
        modelBuilder.HasPostgresExtension("postgis");

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FixturesDbContext).Assembly);
        modelBuilder.AddTransactionalOutboxEntities();

        modelBuilder.IgnoreDomainEvents();
        modelBuilder.ApplySoftDeleteQueryFilters();

        base.OnModelCreating(modelBuilder);
    }

    // Inside a consumer the command joins the transaction of the consumer outbox, which saves the context once the
    // consumer returns. A command that does not commit must leave nothing behind for that save, apart from the
    // inbox and outbox entries of MassTransit.
    private async Task<TResult> JoinTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        Func<TResult, bool> shouldCommit,
        CancellationToken cancellationToken)
    {
        var result = await operation(cancellationToken);

        if (!shouldCommit(result))
            DiscardDomainChanges();

        return result;
    }

    private void DiscardDomainChanges()
    {
        var entries = ChangeTracker.Entries()
            .Where(entry => entry.Entity is not (InboxState or OutboxMessage or OutboxState))
            .ToList();

        foreach (var entry in entries)
        {
            if (entry.Entity is IHasDomainEvents aggregate)
                aggregate.ClearDomainEvents();

            switch (entry.State)
            {
                case EntityState.Added:
                    entry.State = EntityState.Detached;
                    break;
                case EntityState.Modified or EntityState.Deleted:
                    entry.CurrentValues.SetValues(entry.OriginalValues);
                    entry.State = EntityState.Unchanged;
                    break;
            }
        }
    }
}
