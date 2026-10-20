using FluentAssertions;
using MassTransit;
using MassTransit.EntityFrameworkCoreIntegration;
using MassTransit.Middleware;
using MassTransit.Middleware.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Application.Messaging.EventBus;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;

namespace Sporeo.BuildingBlocks.Infrastructure.Tests.Messaging;

public sealed class EventBusOutboxRegistrationTests
{
    [Fact]
    public async Task AddBuildingBlocksEventBus_WithoutConsumers_ShouldComposeThePublishingOutbox()
    {
        // The composition of a host that only publishes, such as --migrate: the bus outbox without consumers.
        await using var provider = CreateServices().BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });

        await using var scope = provider.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IEventBus>().Should().NotBeNull();
        scope.ServiceProvider.GetRequiredService<IOutboxContextFactory<TestOutboxDbContext>>()
            .Should().BeOfType<EntityFrameworkOutboxContextFactory<TestOutboxDbContext>>();
        provider.GetService<IBusOutboxNotification>().Should().NotBeNull("the bus outbox delivers messages saved outside consumers");
        provider.GetRequiredService<IOptions<EventBusOutboxOptions>>().Value.DuplicateDetectionWindow
            .Should().Be(TimeSpan.FromDays(1));
    }

    [Fact]
    public void AddBuildingBlocksEventBus_ShouldInvokeTheConsumerRegistration()
    {
        var invoked = false;

        CreateServices(configureConsumers: _ => invoked = true);

        invoked.Should().BeTrue();
    }

    [Theory]
    [InlineData("00:00:00")]
    [InlineData("00:00:59")]
    [InlineData("30.00:00:01")]
    public void AddBuildingBlocksEventBus_WithWindowOutOfRange_ShouldFailValidation(string window)
    {
        var act = () => CreateServices(values => values["EventBus:Outbox:DuplicateDetectionWindow"] = window);

        act.Should().Throw<OptionsValidationException>()
            .Which.Failures.Should().Contain(failure =>
                failure.StartsWith("EventBus:Outbox") && failure.Contains("must be between"));
    }

    [Fact]
    public void AddBuildingBlocksEventBus_WithWindowShorterThanTheRetryBudget_ShouldFailValidation()
    {
        // The default budget redelivers for up to 2 hours, so a duplicate could arrive after the inbox forgot it.
        var act = () => CreateServices(values => values["EventBus:Outbox:DuplicateDetectionWindow"] = "01:00:00");

        act.Should().Throw<OptionsValidationException>()
            .Which.Failures.Should().ContainSingle(failure => failure.Contains("retry budget"));
    }

    [Fact]
    public void AddBuildingBlocksEventBus_WithSmallerRetryBudget_ShouldAcceptShorterWindow()
    {
        var act = () => CreateServices(values =>
        {
            values["EventBus:Outbox:DuplicateDetectionWindow"] = "01:00:00";
            values["EventBus:Retry:RedeliveryLimit"] = "1";
        });

        act.Should().NotThrow();
    }

    [Fact]
    public async Task OutboxOptions_WithRetryBudgetRaisedInCode_ShouldStillResolve()
    {
        // The retry budget is checked once, on the configuration, while the bus is registered. Retry options changed
        // in code later must not make the startup validation disagree with it: at startup only the range counts.
        var services = CreateServices(values => values["EventBus:Outbox:DuplicateDetectionWindow"] = "1.00:00:00");
        services.Configure<EventBusRetryOptions>(options =>
        {
            options.RedeliveryLimit = 20;
            options.RedeliveryMaxInterval = TimeSpan.FromDays(1);
        });
        await using var provider = services.BuildServiceProvider();

        var act = () => provider.GetRequiredService<IOptions<EventBusOutboxOptions>>().Value;

        act.Should().NotThrow().Which.DuplicateDetectionWindow.Should().Be(TimeSpan.FromDays(1));
    }

    private static IServiceCollection CreateServices(
        Action<Dictionary<string, string?>>? configure = null,
        Action<IBusRegistrationConfigurator>? configureConsumers = null)
    {
        var values = new Dictionary<string, string?>
        {
            ["ConnectionStrings:rabbitmq"] = "amqp://guest:guest@localhost:5672"
        };

        configure?.Invoke(values);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<TestOutboxDbContext>(options => options.UseSqlServer(TestOutboxDbContext.ConnectionString));
        services.AddBuildingBlocksEventBus<TestOutboxDbContext>(configuration, "tests", configureConsumers);

        return services;
    }
}
