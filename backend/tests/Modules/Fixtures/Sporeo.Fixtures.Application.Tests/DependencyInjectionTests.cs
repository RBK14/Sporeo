using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Application.Behaviors;

namespace Sporeo.Fixtures.Application.Tests;

public sealed class DependencyInjectionTests
{
    [Fact]
    public void AddApplication_ShouldRegisterTransactionBehaviorBeforeCommitBehavior()
    {
        // Catalog locks are held only while the transaction is open, so the commit must run inside it:
        // MediatR applies pipeline behaviors outermost-first in registration order.
        var behaviors = new ServiceCollection()
            .AddApplication()
            .Where(descriptor => descriptor.ServiceType == typeof(IPipelineBehavior<,>))
            .Select(descriptor => descriptor.ImplementationType)
            .ToList();

        var transactionIndex = behaviors.IndexOf(typeof(TransactionBehavior<,>));
        var commitIndex = behaviors.IndexOf(typeof(CommitBehavior<,>));

        transactionIndex.Should().BeGreaterThanOrEqualTo(0);
        commitIndex.Should().BeGreaterThan(transactionIndex);
    }
}
