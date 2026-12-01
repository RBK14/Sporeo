// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using MassTransit.EntityFrameworkCoreIntegration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Infrastructure.Persistence;
using Sporeo.Identity.Infrastructure.Tests.Persistence;
using Sporeo.Identity.Messaging.Contracts.Events;
using Sporeo.Testing.MassTransit;
using Sporeo.Testing.Postgres;

namespace Sporeo.Identity.Infrastructure.Tests.Accounts;

/// <summary>
/// Runs account creation with the real bus outbox on PostgreSQL. The bus is never started, as in the migrator:
/// the event only has to reach <c>identity.outbox_message</c> in the same transaction as the account.
/// </summary>
[Collection(IdentityPostgresCollection.Name)]
public sealed class AccountServiceOutboxPostgresTests : IAsyncLifetime
{
    private const string DatabaseName = "Sporeo_Identity_Outbox_Tests";
    private const string Email = "player@sporeo.local";
    private const string AdminEmail = "admin@sporeo.local";

    private readonly FailOnOutboxSaveInterceptor _interceptor = new();
    private ServiceProvider _provider = null!;

    public async Task InitializeAsync()
    {
        await PostgresTestDatabase.PrepareDatabaseAsync(DatabaseName);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:identity-db"] = PostgresTestDatabase.CreateConnectionString(DatabaseName),
                ["ConnectionStrings:rabbitmq"] = "amqp://guest:guest@localhost:5672",
                ["Identity:Seed:Enabled"] = "true",
                ["Identity:Seed:AdminEmail"] = AdminEmail,
                ["Identity:Seed:AdminPassword"] = "Admin123!",
                ["Identity:Seed:AdminDisplayName"] = "Root"
            })
            .Build();

        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(Environments.Development);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(environment);
        // The same composition as the migrator, so the seed test fails when that host loses the event bus.
        services.AddPersistence(configuration).AddDatabaseSeed(configuration).AddEventBus(configuration);
        services.ConfigureDbContext<IdentityDbContext>(options => options.AddInterceptors(_interceptor));

        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

        // Migrates and seeds like the migrator: the administrator's event goes to the outbox without a running bus.
        await _provider.InitializeDatabaseAsync();
    }

    public async Task DisposeAsync() => await _provider.DisposeAsync();

    [Fact]
    public async Task InitializeDatabaseAsync_ShouldRecordTheSeededAdministratorInTheOutbox()
    {
        await using var scope = _provider.CreateAsyncScope();
        var admin = (await scope.ServiceProvider.GetRequiredService<IAccountService>().FindByEmailAsync(AdminEmail))!;

        var registered = (await ReadRegistrationsAsync(admin.Id)).Should().ContainSingle().Subject;

        registered.UserId.Should().Be(admin.Id);
        registered.Email.Should().Be(AdminEmail);
        registered.DisplayName.Should().Be("Root");
    }

    [Fact]
    public async Task CreateAsync_ShouldSaveTheAccountAndItsRegistrationEventTogether()
    {
        var result = await CreateAsync();

        result.IsSuccess.Should().BeTrue();
        (await GetOutboxMessagesAsync()).Should().ContainSingle(
            message => message.MessageId == result.Value,
            "the account id is the message id, so the consumers drop a redelivered registration");
        var registered = (await ReadRegistrationsAsync(result.Value)).Should().ContainSingle().Subject;
        registered.UserId.Should().Be(result.Value);
        registered.Email.Should().Be(Email);
        registered.DisplayName.Should().Be("Player");

        await using var scope = _provider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        (await dbContext.Users.CountAsync(user => user.Id == result.Value)).Should().Be(1);
        (await dbContext.UserRoles.CountAsync(role => role.UserId == result.Value)).Should().Be(1);
    }

    [Theory]
    [InlineData("PLAYER@sporeo.local", "Player123")]
    [InlineData("other@sporeo.local", "short")]
    public async Task CreateAsync_WhenTheAccountIsRejected_ShouldRecordNoRegistrationEvent(string email, string password)
    {
        // The taken address only collides once the first account exists.
        (await CreateAsync()).IsSuccess.Should().BeTrue();
        var messagesBefore = (await GetOutboxMessagesAsync()).Count;

        var result = await CreateAsync(email, password);

        result.IsFailure.Should().BeTrue();
        (await GetOutboxMessagesAsync()).Should().HaveCount(
            messagesBefore,
            "a registration event for a rejected account would create a profile for an account that does not exist");
    }

    [Fact]
    public async Task CreateAsync_WhenSavingTheEventFails_ShouldLeaveNeitherAccountNorMessage()
    {
        var messagesBefore = (await GetOutboxMessagesAsync()).Count;
        _interceptor.Enabled = true;

        var create = () => CreateAsync();

        await create.Should().ThrowAsync<InvalidOperationException>().WithMessage(FailOnOutboxSaveInterceptor.Message);
        _interceptor.Enabled = false;

        await using var scope = _provider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        (await dbContext.Users.AnyAsync(user => user.NormalizedEmail == Email.ToUpperInvariant())).Should().BeFalse();
        (await dbContext.UserRoles.CountAsync()).Should().Be(2, "only the seeded administrator keeps its roles");
        (await GetOutboxMessagesAsync()).Should().HaveCount(messagesBefore);
    }

    [Fact]
    public async Task CreateAsync_WhenSavingTheEventFailsTransiently_ShouldRetryAndSaveEverythingOnce()
    {
        var statesBefore = await CountOutboxStatesAsync();
        // The Npgsql retrying strategy treats a timeout as transient and repeats the whole attempt.
        _interceptor.FailWith(() => new TimeoutException("Transient failure while saving the outbox message."), times: 1);

        var result = await CreateAsync();

        _interceptor.Enabled = false;
        result.IsSuccess.Should().BeTrue();

        await using var scope = _provider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        (await dbContext.Users.CountAsync(user => user.NormalizedEmail == Email.ToUpperInvariant())).Should().Be(1);
        (await dbContext.UserRoles.CountAsync(role => role.UserId == result.Value)).Should().Be(1);
        (await GetOutboxMessagesAsync()).Should().ContainSingle(message => message.MessageId == result.Value);
        (await CountOutboxStatesAsync()).Should().Be(statesBefore + 1, "only the committed attempt keeps its outbox");
    }

    private async Task<int> CountOutboxStatesAsync()
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IdentityDbContext>().Set<OutboxState>().CountAsync();
    }

    private async Task<BuildingBlocks.Domain.Results.Result<Guid>> CreateAsync(
        string email = Email,
        string password = "Player123")
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAccountService>()
            .CreateAsync(new NewAccount(email, password, [Roles.User], EmailConfirmed: false, "Player"));
    }

    private async Task<IReadOnlyList<UserRegisteredIntegrationEvent>> ReadRegistrationsAsync(Guid userId)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await OutboxMessages.ReadAsync<UserRegisteredIntegrationEvent>(
            scope.ServiceProvider.GetRequiredService<IdentityDbContext>(),
            userId);
    }

    private async Task<List<OutboxMessage>> GetOutboxMessagesAsync()
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IdentityDbContext>()
            .Set<OutboxMessage>()
            .AsNoTracking()
            .ToListAsync();
    }
}
