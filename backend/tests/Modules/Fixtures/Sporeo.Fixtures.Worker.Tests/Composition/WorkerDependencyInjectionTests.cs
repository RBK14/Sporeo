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
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Domain.Leagues.Events;
using Sporeo.Fixtures.Domain.Venues.Events;
using Sporeo.Fixtures.Infrastructure.Integration;
using Sporeo.Fixtures.Infrastructure.Persistence;
using Sporeo.Fixtures.Infrastructure.Persistence.Messaging;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using Sporeo.Fixtures.Worker;
using Sporeo.Fixtures.Worker.Configuration;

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
        services.GetServices<INotificationHandler<DomainEventNotification<VenueCreatedDomainEvent>>>().Should().ContainSingle();
        services.GetRequiredService<DomainEventConsumer<VenueCreatedDomainEvent>>().Should().NotBeNull();
        services.GetRequiredService<IBusOutboxNotification>().Should().NotBeNull();
        services.GetRequiredService<DomainEventOutboxInterceptor>().Should().NotBeNull();
        services.GetRequiredService<IExternalProviderGateway>().Should().NotBeNull();
        services.GetRequiredService<IExternalProviderIdResolver>().Should().NotBeNull();
        services.GetRequiredService<IOptions<WorkerOptions>>().Value.DispatcherCron.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void MigrateComposition_ShouldSaveDomainEventsThroughThePublishingOutboxWithoutConsumers()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:fixtures-db"] = "Server=127.0.0.1,1433;Database=fixtures;User ID=sa;Password=placeholder;TrustServerCertificate=true",
            ["ConnectionStrings:rabbitmq"] = "amqp://guest:guest@localhost:5672"
        });
        builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        }));

        // The same composition as --migrate in Program: the seeder saves monitored leagues, which raise events.
        builder.Services
            .AddDatabase(builder.Configuration)
            .AddBuildingBlocksEventBus<FixturesDbContext>(builder.Configuration, FixturesDomainEventQueues.EndpointPrefix);

        using var host = builder.Build();
        using var scope = host.Services.CreateScope();

        scope.ServiceProvider.GetRequiredService<FixturesDbContext>().Should().NotBeNull();
        scope.ServiceProvider.GetRequiredService<IBusOutboxNotification>().Should().NotBeNull();
        scope.ServiceProvider.GetService<DomainEventConsumer<LeagueMonitoringEnabledDomainEvent>>().Should().BeNull();
    }

    [Fact]
    public void WorkerOptions_WithInvalidCron_ShouldFailValidation()
    {
        using var host = CreateHost(values =>
        {
            values["Worker:DispatcherCron"] = "not-a-cron";
        });

        var act = () => _ = host.Services.GetRequiredService<IOptions<WorkerOptions>>().Value;

        act.Should().Throw<OptionsValidationException>()
            .Which.Message.Should().Contain(nameof(WorkerOptions.DispatcherCron));
    }

    private static IHost CreateHost(Action<Dictionary<string, string?>>? configure = null)
    {
        var values = new Dictionary<string, string?>
        {
            ["ConnectionStrings:fixtures-db"] = "Server=127.0.0.1,1433;Database=fixtures;User ID=sa;Password=placeholder;TrustServerCertificate=true",
            ["ConnectionStrings:quartz-db"] = "Server=127.0.0.1,1433;Database=quartz;User ID=sa;Password=placeholder;TrustServerCertificate=true",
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

        builder.Services.AddConfiguration(builder.Configuration);
        builder.Services.AddApplication(includeDomainEventHandlers: true);
        builder.Services.AddPersistence(builder.Configuration);
        builder.Services.AddBuildingBlocksCaching(builder.Configuration, "fixtures-cache_");
        builder.Services.AddTheSportsDb(builder.Configuration);
        builder.Services.AddEventBus(builder.Configuration);
        builder.Services.AddServices(builder.Configuration);

        return builder.Build();
    }
}
