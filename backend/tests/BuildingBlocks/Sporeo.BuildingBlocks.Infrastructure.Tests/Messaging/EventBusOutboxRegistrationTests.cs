// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using MassTransit;
using MassTransit.EntityFrameworkCoreIntegration;
using MassTransit.Middleware;
using MassTransit.Middleware.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Application.Messaging;
using Sporeo.BuildingBlocks.Infrastructure.Messaging;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;

namespace Sporeo.BuildingBlocks.Infrastructure.Tests.Messaging;

public sealed class EventBusOutboxRegistrationTests
{
    [Fact]
    public async Task AddBuildingBlocksEventBus_WithoutConsumers_ShouldComposeThePublishingOutbox()
    {
        // The composition of a host that only publishes, such as a migrator: the bus outbox without consumers.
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
        provider.GetRequiredService<IOptions<InboxCleanupServiceOptions<TestOutboxDbContext>>>().Value.DuplicateDetectionWindow
            .Should().Be(TimeSpan.FromDays(1));
    }

    // The services keep no EventBus section in their appsettings: the defaults of the options are the only source.
    [Fact]
    public void AddBuildingBlocksEventBus_WithoutEventBusSection_ShouldValidateTheDefaults()
    {
        using var provider = CreateServices().BuildServiceProvider();

        var retry = provider.GetRequiredService<IOptions<EventBusRetryOptions>>().Value;

        retry.ImmediateRetryLimit.Should().Be(new EventBusRetryOptions().ImmediateRetryLimit);
        retry.RedeliveryLimit.Should().Be(new EventBusRetryOptions().RedeliveryLimit);
        provider.GetRequiredService<IOptions<InboxCleanupServiceOptions<TestOutboxDbContext>>>().Value.DuplicateDetectionWindow
            .Should().Be(new EventBusOutboxOptions().DuplicateDetectionWindow);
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
    public async Task AddBuildingBlocksEventBus_ShouldLockOutboxRowsWithThePostgresStatements()
    {
        // The lock statements are only built here, never run, so no database is needed to check them.
        await using var provider = CreateServices().BuildServiceProvider();

        provider.GetRequiredService<IOptions<EntityFrameworkOutboxOptions<TestOutboxDbContext>>>().Value.LockStatementProvider
            .Should().BeOfType<PostgresLockStatementProvider>();
    }

    [Fact]
    public async Task OutboxLockStatements_ShouldUseTheSnakeCaseNamesOfTheModel()
    {
        // The statements are built from the table and column names of the EF Core model, so the naming convention of
        // UsePostgres reaches them; with the MassTransit default names they would query tables that do not exist.
        await using var provider = CreateServices().BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TestOutboxDbContext>();
        var lockStatements = provider.GetRequiredService<IOptions<EntityFrameworkOutboxOptions<TestOutboxDbContext>>>()
            .Value.LockStatementProvider;

        var outboxStatement = lockStatements.GetOutboxStatement(dbContext);
        var inboxStatement = lockStatements.GetRowLockStatement<InboxState>(
            dbContext, nameof(InboxState.MessageId), nameof(InboxState.ConsumerId));

        outboxStatement.Should().Contain("outbox_state").And.Contain("FOR UPDATE").And.NotContain("OutboxState");
        inboxStatement.Should().Contain("inbox_state").And.Contain("message_id").And.Contain("consumer_id")
            .And.NotContain("InboxState");
    }

    [Fact]
    public async Task InboxWindow_ShouldComeFromTheConfigurationOnly()
    {
        // The window and its retry budget check are read once, from the configuration, while the bus is registered;
        // retry options changed in code later neither fail the registration nor change the window of the inbox.
        var services = CreateServices(values => values["EventBus:Outbox:DuplicateDetectionWindow"] = "2.00:00:00");
        services.Configure<EventBusRetryOptions>(options =>
        {
            options.RedeliveryLimit = 20;
            options.RedeliveryMaxInterval = TimeSpan.FromDays(1);
        });
        await using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IOptions<InboxCleanupServiceOptions<TestOutboxDbContext>>>().Value.DuplicateDetectionWindow
            .Should().Be(TimeSpan.FromDays(2));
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
        services.AddDbContext<TestOutboxDbContext>(options => options.UsePostgres(TestOutboxDbContext.ConnectionString));
        services.AddBuildingBlocksEventBus<TestOutboxDbContext>(configuration, "tests", configureConsumers);

        return services;
    }
}
