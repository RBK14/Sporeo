using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Sporeo.BuildingBlocks.Infrastructure.Tests.Messaging;

/// <summary>
/// A context with only the MassTransit inbox and outbox, as a service would map them.
/// </summary>
public sealed class TestOutboxDbContext(DbContextOptions<TestOutboxDbContext> options) : DbContext(options)
{
    public const string ConnectionString = "Server=localhost;Database=Outbox;Trusted_Connection=True";

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.AddTransactionalOutboxEntities();
    }
}
