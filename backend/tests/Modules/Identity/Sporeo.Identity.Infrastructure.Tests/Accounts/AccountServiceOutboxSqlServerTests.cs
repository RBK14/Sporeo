using System.Text.Json;
using FluentAssertions;
using MassTransit.EntityFrameworkCoreIntegration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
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
using Sporeo.Testing.SqlServer;

namespace Sporeo.Identity.Infrastructure.Tests.Accounts;

/// <summary>
/// Runs account creation with the real bus outbox on SQL Server. The bus is never started, as in <c>--migrate</c>:
/// the event only has to reach <c>identity.OutboxMessage</c> in the same transaction as the account.
/// </summary>
[Collection(IdentitySqlServerCollection.Name)]
public sealed class AccountServiceOutboxSqlServerTests : IAsyncLifetime
{
    private const string DatabaseName = "Sporeo_Identity_Outbox_Tests";
    private const string Email = "player@sporeo.local";
    private const string AdminEmail = "admin@sporeo.local";

    private readonly FailOnOutboxSaveInterceptor _interceptor = new();
    private ServiceProvider _provider = null!;

    public async Task InitializeAsync()
    {
        await SqlServerTestDatabase.EnsureAvailableAsync();
        await SqlServerTestDatabase.RecreateDatabaseAsync(DatabaseName);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:identity-db"] = SqlServerTestDatabase.CreateConnectionString(DatabaseName),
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
        // The same composition as --migrate, so the seed test fails when that host loses the event bus.
        services.AddDatabaseInitialization(configuration);
        services.ConfigureDbContext<IdentityDbContext>(options => options.AddInterceptors(_interceptor));

        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

        // Migrates and seeds like --migrate: the administrator's event goes to the outbox without a running bus.
        await _provider.InitializeDatabaseAsync();
    }

    public async Task DisposeAsync() => await _provider.DisposeAsync();

    [Fact]
    public async Task InitializeDatabaseAsync_ShouldRecordTheSeededAdministratorInTheOutbox()
    {
        await using var scope = _provider.CreateAsyncScope();
        var admin = (await scope.ServiceProvider.GetRequiredService<IAccountService>().FindByEmailAsync(AdminEmail))!;

        var messages = await GetOutboxMessagesAsync();

        var message = messages.Should().ContainSingle(m => m.MessageId == admin.Id).Subject;
        var registered = ReadEvent(message);
        registered.UserId.Should().Be(admin.Id);
        registered.Email.Should().Be(AdminEmail);
        registered.DisplayName.Should().Be("Root");
    }

    [Fact]
    public async Task CreateAsync_ShouldSaveTheAccountAndItsRegistrationEventTogether()
    {
        var result = await CreateAsync();

        result.IsSuccess.Should().BeTrue();
        var message = (await GetOutboxMessagesAsync()).Should().ContainSingle(m => m.MessageId == result.Value).Subject;
        message.MessageType.Should().Contain(nameof(UserRegisteredIntegrationEvent));
        var registered = ReadEvent(message);
        registered.UserId.Should().Be(result.Value);
        registered.Email.Should().Be(Email);
        registered.DisplayName.Should().Be("Player");

        await using var scope = _provider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        (await dbContext.Users.CountAsync(user => user.Id == result.Value)).Should().Be(1);
        (await dbContext.UserRoles.CountAsync(role => role.UserId == result.Value)).Should().Be(1);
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
        // The SQL Server retrying strategy treats a timeout as transient and repeats the whole attempt.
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

    private async Task<BuildingBlocks.Domain.Results.Result<Guid>> CreateAsync()
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAccountService>()
            .CreateAsync(new NewAccount(Email, "Player123", [Roles.User], EmailConfirmed: false, "Player"));
    }

    // The outbox keeps the serialized MassTransit envelope; the event is its "message".
    private static UserRegisteredIntegrationEvent ReadEvent(OutboxMessage message) =>
        JsonSerializer.Deserialize<OutboxEnvelope>(message.Body, new JsonSerializerOptions(JsonSerializerDefaults.Web))!
            .Message;

    private sealed record OutboxEnvelope(UserRegisteredIntegrationEvent Message);

    private async Task<List<OutboxMessage>> GetOutboxMessagesAsync()
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IdentityDbContext>()
            .Set<OutboxMessage>()
            .AsNoTracking()
            .ToListAsync();
    }

    /// <summary>
    /// Fails the save that writes the outbox message, the last step before the commit, after UserManager has already
    /// saved the account and its roles within the transaction.
    /// </summary>
    private sealed class FailOnOutboxSaveInterceptor : SaveChangesInterceptor
    {
        public const string Message = "Saving the outbox message failed.";

        private Func<Exception>? _failure;
        private int _remainingFailures;

        public bool Enabled
        {
            set => FailWith(value ? () => new InvalidOperationException(Message) : null, int.MaxValue);
        }

        /// <summary>
        /// Fails the next <paramref name="times"/> saves of an outbox message with the exception, then lets them pass.
        /// </summary>
        public void FailWith(Func<Exception>? failure, int times)
        {
            _failure = failure;
            _remainingFailures = times;
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (_failure is not null &&
                _remainingFailures > 0 &&
                eventData.Context!.ChangeTracker.Entries<OutboxMessage>().Any())
            {
                _remainingFailures--;
                throw _failure();
            }

            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }
}
