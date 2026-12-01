// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using MassTransit.Middleware.Outbox;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.DomainEvents;
using Sporeo.Fixtures.Domain.Leagues.Events;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;

namespace Sporeo.Fixtures.Migrator.Tests;

public sealed class MigratorServicesTests
{
    // The seeder saves monitored leagues, which raise events: they go to the outbox of the bus, which has no consumers.
    [Fact]
    public void AddFixturesMigrator_ShouldSaveDomainEventsThroughThePublishingOutboxWithoutConsumers()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:fixtures-db"] = "Host=127.0.0.1;Port=5432;Database=fixtures;Username=postgres;Password=placeholder",
            ["ConnectionStrings:rabbitmq"] = "amqp://guest:guest@localhost:5672"
        });
        builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        }));

        builder.Services.AddFixturesMigrator(builder.Configuration);

        using var host = builder.Build();
        using var scope = host.Services.CreateScope();

        scope.ServiceProvider.GetRequiredService<FixturesDbContext>().Should().NotBeNull();
        scope.ServiceProvider.GetRequiredService<IBusOutboxNotification>().Should().NotBeNull();
        scope.ServiceProvider.GetService<DomainEventConsumer<LeagueMonitoringEnabledDomainEvent>>().Should().BeNull();
    }
}
