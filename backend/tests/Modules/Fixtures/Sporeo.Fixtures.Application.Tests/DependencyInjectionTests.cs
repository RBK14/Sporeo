// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Application.Behaviors;
using Sporeo.BuildingBlocks.Application.Messaging.DomainEvents;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Leagues.EventHandlers;
using Sporeo.Fixtures.Application.Venues.Commands.ApplyVenueGeocodingResult;
using Sporeo.Fixtures.Application.Venues.EventHandlers;

namespace Sporeo.Fixtures.Application.Tests;

public sealed class DependencyInjectionTests
{
    [Fact]
    public void AddApplication_ShouldRegisterTransactionBehaviorBeforeCommitBehavior()
    {
        // Aggregate locks are held only while the transaction is open, so the commit must run inside it:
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

    [Fact]
    public void AddApplication_ByDefault_ShouldNotRegisterDomainEventHandlers()
    {
        // Domain events are dispatched only by the consumers of their queues, so hosts without them skip their handlers.
        var services = new ServiceCollection().AddApplication();

        DomainEventHandlerTypes(services).Should().BeEmpty();
        HasApplyVenueGeocodingResultHandler(services).Should().BeTrue();
    }

    [Fact]
    public void AddApplication_WithDomainEventHandlers_ShouldRegisterThemAlongsideRequestHandlers()
    {
        var services = new ServiceCollection().AddApplication(includeDomainEventHandlers: true);

        DomainEventHandlerTypes(services).Should().BeEquivalentTo(
        [
            typeof(VenueGeocodingRequestedDomainEventHandler),
            typeof(LeagueMonitoringEnabledDomainEventHandler)
        ]);
        HasApplyVenueGeocodingResultHandler(services).Should().BeTrue();
    }

    private static IEnumerable<Type?> DomainEventHandlerTypes(IServiceCollection services) =>
        services
            .Where(descriptor =>
                descriptor.ServiceType.IsGenericType
                && descriptor.ServiceType.GetGenericTypeDefinition() == typeof(INotificationHandler<>)
                && descriptor.ServiceType.GenericTypeArguments[0].IsGenericType
                && descriptor.ServiceType.GenericTypeArguments[0].GetGenericTypeDefinition() == typeof(DomainEventNotification<>))
            .Select(descriptor => descriptor.ImplementationType);

    private static bool HasApplyVenueGeocodingResultHandler(IServiceCollection services) =>
        services.Any(descriptor =>
            descriptor.ServiceType == typeof(IRequestHandler<ApplyVenueGeocodingResultCommand, Result>));
}
