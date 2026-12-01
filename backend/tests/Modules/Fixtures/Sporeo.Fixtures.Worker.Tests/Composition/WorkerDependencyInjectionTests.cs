// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using MassTransit;
using MassTransit.Middleware.Outbox;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Application.Abstractions.Caching;
using Sporeo.BuildingBlocks.Application.Messaging.DomainEvents;
using Sporeo.BuildingBlocks.Application.Messaging;
using Sporeo.BuildingBlocks.Infrastructure;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.DomainEvents;
using Sporeo.Fixtures.Application;
using Sporeo.Fixtures.Application.Catalogs.Refresh;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Domain.Venues.Events;
using Sporeo.Fixtures.Infrastructure.Integration;
using Sporeo.Fixtures.Infrastructure.Persistence;
using Sporeo.Fixtures.Worker;
using Sporeo.Fixtures.Worker.Configuration;
using Sporeo.Fixtures.Worker.Jobs.Catalogs;
using Sporeo.Fixtures.Worker.Messaging.Catalogs;

namespace Sporeo.Fixtures.Worker.Tests.Composition;

public sealed class WorkerDependencyInjectionTests
{
    [Fact]
    public void ServiceProvider_WithValidateScopesAndValidateOnBuild_ShouldComposeSuccessfully()
    {
        using var host = CreateHost();

        using var scope = host.Services.CreateScope();
        var services = scope.ServiceProvider;

        services.GetRequiredService<ISender>().Should().NotBeNull();
        services.GetRequiredService<ICacheService>().Should().NotBeNull();
        services.GetRequiredService<IEventBus>().Should().NotBeNull();
        // The Worker consumes the domain event queues, so it must be able to dispatch the events to their handlers.
        services.GetServices<INotificationHandler<DomainEventNotification<VenueGeocodingRequestedDomainEvent>>>().Should().ContainSingle();
        services.GetRequiredService<DomainEventConsumer<VenueGeocodingRequestedDomainEvent>>().Should().NotBeNull();
        services.GetRequiredService<IBusOutboxNotification>().Should().NotBeNull();
        services.GetRequiredService<DomainEventOutboxInterceptor>().Should().NotBeNull();
        services.GetRequiredService<IExternalProviderGateway>().Should().NotBeNull();
        services.GetRequiredService<IExternalProviderIdResolver>().Should().NotBeNull();
        services.GetRequiredService<IOptions<WorkerOptions>>().Value.DispatcherCron.Should().NotBeNullOrWhiteSpace();
        // The worker owns every call to the external provider, the catalog refresh included.
        services.GetRequiredService<ICatalogRefresher>().Should().NotBeNull();
        services.GetRequiredService<CatalogRefreshRequestedConsumer>().Should().NotBeNull();
        host.Services.GetServices<IHostedService>().Should().ContainSingle(service => service is CatalogWarmupService);
    }

    [Theory]
    [InlineData(nameof(WorkerOptions.DispatcherCron), "not-a-cron")]
    [InlineData(nameof(WorkerOptions.LongTermSyncCron), "not-a-cron")]
    [InlineData(nameof(WorkerOptions.CatalogRefreshCron), "not-a-cron")]
    [InlineData(nameof(WorkerOptions.DispatcherCron), " ")]
    public void WorkerOptions_WithInvalidCron_ShouldFailValidation(string property, string value)
    {
        using var host = CreateHost(values =>
        {
            values[$"Worker:{property}"] = value;
        });

        var act = () => _ = host.Services.GetRequiredService<IOptions<WorkerOptions>>().Value;

        act.Should().Throw<OptionsValidationException>()
            .Which.Message.Should().Contain(property);
    }

    private static IHost CreateHost(Action<Dictionary<string, string?>>? configure = null)
    {
        var values = new Dictionary<string, string?>
        {
            ["ConnectionStrings:fixtures-db"] = "Host=127.0.0.1;Port=5432;Database=fixtures;Username=postgres;Password=placeholder",
            ["ConnectionStrings:quartz-db"] = "Host=127.0.0.1;Port=5432;Database=quartz;Username=postgres;Password=placeholder",
            ["ConnectionStrings:redis"] = "localhost:6379",
            ["ConnectionStrings:rabbitmq"] = "amqp://guest:guest@localhost:5672",
            ["Worker:DispatcherCron"] = "0 30 * * * ?",
            ["Worker:LongTermSyncCron"] = "0 0 3 * * ?",
            ["ExternalProviders:TheSportsDb:BaseUrl"] = "https://www.thesportsdb.com/api/v1/json",
            ["ExternalProviders:TheSportsDb:ApiKey"] = "test-api-key"
        };

        configure?.Invoke(values);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddConfiguration(configuration);
        builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        }));

        builder.Services.AddApplication(includeDomainEventHandlers: true);
        builder.Services.AddCatalogRefresh();
        builder.Services.AddPersistence(builder.Configuration);
        builder.Services.AddBuildingBlocksCaching(builder.Configuration, "fixtures-cache_");
        builder.Services.AddTheSportsDb(builder.Configuration);
        builder.Services.AddEventBus(builder.Configuration);
        builder.Services.AddServices(builder.Configuration);

        return builder.Build();
    }
}
