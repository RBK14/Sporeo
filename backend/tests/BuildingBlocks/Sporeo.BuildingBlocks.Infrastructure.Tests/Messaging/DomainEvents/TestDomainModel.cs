using Microsoft.EntityFrameworkCore;
using Sporeo.BuildingBlocks.Domain.Events;
using Sporeo.BuildingBlocks.Domain.Models;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.DomainEvents;

namespace Sporeo.BuildingBlocks.Infrastructure.Tests.Messaging.DomainEvents;

public sealed record TestAggregateId : TypedIdBase
{
    private TestAggregateId(Guid value) : base(value)
    {
    }

    public static TestAggregateId New() => new(Guid.NewGuid());

    public static TestAggregateId FromValue(Guid value) => new(value);
}

public sealed record TestAggregateCreatedDomainEvent(TestAggregateId AggregateId) : DomainEvent;

public sealed record UnmappedDomainEvent(TestAggregateId AggregateId) : DomainEvent;

public sealed class TestAggregate : AggregateRoot<Guid>
{
    private TestAggregate(Guid id) : base(id)
    {
    }

    public static TestAggregate Create(params Func<TestAggregateId, IDomainEvent>[] events)
    {
        var aggregate = new TestAggregate(Guid.NewGuid());
        var aggregateId = TestAggregateId.FromValue(aggregate.Id);

        foreach (var createEvent in events)
            aggregate.AddDomainEvent(createEvent(aggregateId));

        return aggregate;
    }
}

public sealed class TestDomainDbContext(DbContextOptions<TestDomainDbContext> options) : DbContext(options)
{
    public DbSet<TestAggregate> Aggregates => Set<TestAggregate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TestAggregate>().HasKey(aggregate => aggregate.Id);
        modelBuilder.IgnoreDomainEvents();
    }
}
