// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using MassTransit.EntityFrameworkCoreIntegration;
using Microsoft.AspNetCore.Identity;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using OpenIddict.Abstractions;
using OpenIddict.EntityFrameworkCore.Models;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Core.Administrators.Abstractions;
using Errors = Sporeo.Identity.Core.Common.Errors;
using Sporeo.Identity.Infrastructure.Accounts;
using Sporeo.Identity.Infrastructure.Persistence;
using Sporeo.Identity.Infrastructure.Tests.Persistence;
using Sporeo.Identity.Messaging.Contracts.Events;
using Sporeo.Testing.MassTransit;
using Sporeo.Testing.Postgres;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Sporeo.Identity.Infrastructure.Tests.Accounts;

/// <summary>
/// Runs the account deletion with the real bus outbox on PostgreSQL: the token entries go with bulk deletes, the last
/// administrator check relies on a serializable transaction and the retries of the execution strategy, and the event
/// has to reach <c>identity.outbox_message</c> in the same transaction; the in-memory provider has none of these.
/// </summary>
[Collection(IdentityPostgresCollection.Name)]
public sealed class AccountDeletionServicePostgresTests : IAsyncLifetime
{
    private const string DatabaseName = "Sporeo_Identity_AccountDeletion_Tests";
    private const string Password = "Player123";
    private const int MaxFailedAccessAttempts = 3;

    private readonly FailOnOutboxSaveInterceptor _interceptor = new();
    private readonly TokenEntryDeleteCollector _tokenEntryDeletes = new();
    private ServiceProvider _provider = null!;

    public async Task InitializeAsync()
    {
        await PostgresTestDatabase.PrepareDatabaseAsync(DatabaseName);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:identity-db"] = PostgresTestDatabase.CreateConnectionString(DatabaseName),
                ["ConnectionStrings:rabbitmq"] = "amqp://guest:guest@localhost:5672",
                ["Identity:Accounts:Lockout:MaxFailedAccessAttempts"] = MaxFailedAccessAttempts.ToString()
            })
            .Build();

        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(Environments.Development);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(environment);
        services.AddPersistence(configuration).AddDatabaseSeed(configuration).AddEventBus(configuration);
        services.ConfigureDbContext<IdentityDbContext>(options => options.AddInterceptors(_interceptor, _tokenEntryDeletes));

        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

        // No administrator is seeded, so each test decides how many there are.
        await _provider.InitializeDatabaseAsync();
    }

    public async Task DisposeAsync() => await _provider.DisposeAsync();

    [Fact]
    public async Task VerifyPasswordAsync_WithTheRightPassword_ShouldReturnTheAccount()
    {
        var (userId, email) = await CreateAccountAsync(Roles.User);

        var result = await VerifyAsync(userId, Password);

        result.Value.Should().Be(new AccountSummary(userId, email));
    }

    [Fact]
    public async Task VerifyPasswordAsync_WithAWrongPassword_ShouldCountTheAttempt()
    {
        var (userId, _) = await CreateAccountAsync(Roles.User);

        var result = await VerifyAsync(userId, "Wrong123");

        result.Error.Should().Be(Errors.Account.IncorrectPassword);
        (await GetUserAsync(userId))!.AccessFailedCount.Should().Be(1);
    }

    [Fact]
    public async Task VerifyPasswordAsync_AfterTooManyWrongPasswords_ShouldLockTheAccountOut()
    {
        var (userId, _) = await CreateAccountAsync(Roles.User);
        for (var attempt = 1; attempt < MaxFailedAccessAttempts; attempt++)
        {
            await VerifyAsync(userId, "Wrong123");
        }

        var last = await VerifyAsync(userId, "Wrong123");
        var right = await VerifyAsync(userId, Password);

        last.Error.Should().Be(Errors.SignIn.LockedOut);
        right.Error.Should().Be(Errors.SignIn.LockedOut, "the right password does not help during the lockout");
    }

    [Fact]
    public async Task VerifyPasswordAsync_ForMissingAccount_ShouldReturnNull()
    {
        var result = await VerifyAsync(Guid.NewGuid(), Password);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeNull();
    }

    [Fact]
    public async Task DeleteAsync_ShouldDeleteTheAccountWithItsSessionsAndRecordTheEvent()
    {
        var (userId, email) = await CreateAccountAsync(Roles.User);
        var (otherId, _) = await CreateAccountAsync(Roles.User);
        // Both kinds of token: one with a subject of its own, one tied to the account only by its authorization.
        await CreateSessionAsync(userId, tokenHasSubject: true);
        await CreateSessionAsync(userId);
        await CreateSessionAsync(otherId, tokenHasSubject: true);

        var result = await DeleteAsync(userId);

        result.Value.Should().BeTrue();
        (await GetUserAsync(userId)).Should().BeNull();
        (await CountUserRowsAsync(userId)).Should().Be(0);
        (await CountTokenEntriesAsync(userId)).Should().Be(0);
        (await CountTokenEntriesAsync(otherId)).Should().Be(2, "the sessions of other accounts stay");

        var deleted = (await ReadDeletionsAsync(userId)).Should().ContainSingle().Subject;
        deleted.DeletedAt.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromMinutes(1));
        var message = (await GetOutboxMessagesAsync()).Single(message =>
            message.MessageType.Contains(nameof(UserDeletedIntegrationEvent)) && message.Body.Contains(userId.ToString()));
        message.MessageId.Should().NotBe(userId, "the account id identifies the registration event");
        message.Body.Should().NotContain(email);
    }

    [Fact]
    public async Task DeleteAsync_ShouldDeleteTheTokenEntriesWithIndexedPredicates()
    {
        // Under the serializable transaction a predicate no single index serves scans the table and range-locks every
        // token until the commit, holding up the sign-ins of all accounts. A small test table cannot show the locks,
        // so the shape of the statements is checked instead: no OR across a join.
        var (userId, _) = await CreateAccountAsync(Roles.User);
        await CreateSessionAsync(userId, tokenHasSubject: true);
        _tokenEntryDeletes.Clear();

        (await DeleteAsync(userId)).Value.Should().BeTrue();

        _tokenEntryDeletes.Commands.Should().HaveCount(3).And.OnlyContain(command =>
            !command.Contains(" OR ", StringComparison.OrdinalIgnoreCase) &&
            !command.Contains("JOIN", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task DeleteAsync_ForMissingAccount_ShouldReturnFalseAndRecordNothing()
    {
        var userId = Guid.NewGuid();

        var result = await DeleteAsync(userId);

        result.Value.Should().BeFalse();
        (await ReadDeletionsAsync(userId)).Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteAsync_OfTheOnlyAdministrator_ShouldFailAndKeepEverything()
    {
        var (userId, _) = await CreateAccountAsync(Roles.Admin, Roles.User);
        await CreateSessionAsync(userId);

        var result = await DeleteAsync(userId);

        result.Error.Should().Be(Errors.Account.LastAdministrator);
        (await GetUserAsync(userId)).Should().NotBeNull();
        (await CountTokenEntriesAsync(userId)).Should().Be(2);
        (await ReadDeletionsAsync(userId)).Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteAsync_OfAnAdministratorWhenAnotherRemains_ShouldDeleteIt()
    {
        var (userId, _) = await CreateAccountAsync(Roles.Admin, Roles.User);
        await CreateAccountAsync(Roles.Admin, Roles.User);

        (await DeleteAsync(userId)).Value.Should().BeTrue();
        (await CountAdministratorsAsync()).Should().Be(1);
    }

    [Fact]
    public async Task DeleteAsync_OfTheLastTwoAdministratorsAtOnce_ShouldKeepOne()
    {
        var (first, _) = await CreateAccountAsync(Roles.Admin, Roles.User);
        var (second, _) = await CreateAccountAsync(Roles.Admin, Roles.User);

        // Both read two administrators unless the transaction serializes them.
        var results = await Task.WhenAll(DeleteAsync(first), DeleteAsync(second));

        results.Count(result => result.IsSuccess).Should().Be(1);
        results.Single(result => result.IsFailure).Error.Should().Be(Errors.Account.LastAdministrator);
        (await CountAdministratorsAsync()).Should().Be(1);
    }

    [Fact]
    public async Task DeleteAsync_AndRevokingTheRoleOfTheLastTwoAdministratorsAtOnce_ShouldKeepOne()
    {
        var (deleted, _) = await CreateAccountAsync(Roles.Admin, Roles.User);
        var (revoked, _) = await CreateAccountAsync(Roles.Admin, Roles.User);

        var results = await Task.WhenAll(DeleteAsync(deleted), RevokeAsync(revoked));

        results.Count(result => result.IsSuccess).Should().Be(1);
        results.Single(result => result.IsFailure).Error.Should().Be(Errors.Account.LastAdministrator);
        (await CountAdministratorsAsync()).Should().Be(1);
    }

    [Fact]
    public async Task DeleteAsync_WhenSavingTheEventFails_ShouldLeaveTheAccountAndItsSessions()
    {
        var (userId, _) = await CreateAccountAsync(Roles.User);
        await CreateSessionAsync(userId);
        _interceptor.Enabled = true;

        var delete = () => DeleteAsync(userId);

        await delete.Should().ThrowAsync<InvalidOperationException>().WithMessage(FailOnOutboxSaveInterceptor.Message);
        _interceptor.Enabled = false;

        (await GetUserAsync(userId)).Should().NotBeNull();
        (await CountUserRowsAsync(userId)).Should().Be(1, "the role of the account stays");
        (await CountTokenEntriesAsync(userId)).Should().Be(2);
        (await ReadDeletionsAsync(userId)).Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteAsync_WhenSavingTheEventFailsTransiently_ShouldRetryAndRecordTheEventOnce()
    {
        var (userId, _) = await CreateAccountAsync(Roles.User);
        await CreateSessionAsync(userId);
        // The Npgsql retrying strategy treats a timeout as transient and repeats the whole attempt.
        _interceptor.FailWith(() => new TimeoutException("Transient failure while saving the outbox message."), times: 1);

        var result = await DeleteAsync(userId);

        _interceptor.Enabled = false;
        result.Value.Should().BeTrue();
        (await GetUserAsync(userId)).Should().BeNull();
        (await CountTokenEntriesAsync(userId)).Should().Be(0);
        (await ReadDeletionsAsync(userId)).Should().ContainSingle();
    }

    private async Task<(Guid Id, string Email)> CreateAccountAsync(params string[] roles)
    {
        var email = $"user-{Guid.NewGuid():N}@sporeo.local";

        await using var scope = _provider.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<IAccountService>()
            .CreateAsync(new NewAccount(email, Password, roles, EmailConfirmed: true, "Player"));

        return (result.Value, email);
    }

    // One session as OpenIddict stores it: an ad-hoc authorization with a refresh token. Unless asked otherwise the token
    // carries no subject of its own, so only its authorization ties it to the account.
    private async Task CreateSessionAsync(Guid userId, bool tokenHasSubject = false)
    {
        await using var scope = _provider.CreateAsyncScope();
        var authorizationManager = scope.ServiceProvider.GetRequiredService<IOpenIddictAuthorizationManager>();
        var tokenManager = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();

        var authorization = await authorizationManager.CreateAsync(new OpenIddictAuthorizationDescriptor
        {
            Subject = userId.ToString(),
            Status = Statuses.Valid,
            Type = AuthorizationTypes.AdHoc,
            CreationDate = DateTimeOffset.UtcNow
        });

        await tokenManager.CreateAsync(new OpenIddictTokenDescriptor
        {
            AuthorizationId = await authorizationManager.GetIdAsync(authorization),
            Subject = tokenHasSubject ? userId.ToString() : null,
            Status = Statuses.Valid,
            Type = TokenTypeHints.RefreshToken,
            CreationDate = DateTimeOffset.UtcNow,
            ExpirationDate = DateTimeOffset.UtcNow.AddDays(14)
        });
    }

    private async Task<Result<AccountSummary?>> VerifyAsync(Guid userId, string password)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAccountDeletionService>()
            .VerifyPasswordAsync(userId, password);
    }

    private async Task<Result<bool>> DeleteAsync(Guid userId)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAccountDeletionService>().DeleteAsync(userId);
    }

    private async Task<Result<bool>> RevokeAsync(Guid userId)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAdministratorRoleService>().RevokeAsync(userId);
    }

    private async Task<User?> GetUserAsync(Guid userId)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IdentityDbContext>().Users
            .AsNoTracking()
            .SingleOrDefaultAsync(user => user.Id == userId);
    }

    // The rows ASP.NET Core Identity keeps per account besides the account itself.
    private async Task<int> CountUserRowsAsync(Guid userId)
    {
        await using var scope = _provider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

        return await dbContext.UserRoles.CountAsync(role => role.UserId == userId) +
               await dbContext.UserClaims.CountAsync(claim => claim.UserId == userId) +
               await dbContext.UserLogins.CountAsync(login => login.UserId == userId) +
               await dbContext.UserTokens.CountAsync(token => token.UserId == userId);
    }

    private async Task<int> CountTokenEntriesAsync(Guid userId)
    {
        var subject = userId.ToString();

        await using var scope = _provider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

        return await dbContext.Set<OpenIddictEntityFrameworkCoreAuthorization<Guid>>()
                   .CountAsync(authorization => authorization.Subject == subject) +
               await dbContext.Set<OpenIddictEntityFrameworkCoreToken<Guid>>()
                   .CountAsync(token => token.Subject == subject ||
                                        (token.Authorization != null && token.Authorization.Subject == subject));
    }

    private async Task<int> CountAdministratorsAsync()
    {
        await using var scope = _provider.CreateAsyncScope();
        return (await scope.ServiceProvider.GetRequiredService<UserManager<User>>().GetUsersInRoleAsync(Roles.Admin)).Count;
    }

    private async Task<List<UserDeletedIntegrationEvent>> ReadDeletionsAsync(Guid userId)
    {
        await using var scope = _provider.CreateAsyncScope();
        var deletions = await OutboxMessages.ReadAsync<UserDeletedIntegrationEvent>(
            scope.ServiceProvider.GetRequiredService<IdentityDbContext>());

        return deletions.Where(deletion => deletion.UserId == userId).ToList();
    }

    private async Task<List<OutboxMessage>> GetOutboxMessagesAsync()
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IdentityDbContext>()
            .Set<OutboxMessage>()
            .AsNoTracking()
            .ToListAsync();
    }

    /// <summary>
    /// Collects the bulk deletes of the OpenIddict token and authorization entries.
    /// </summary>
    private sealed class TokenEntryDeleteCollector : DbCommandInterceptor
    {
        private readonly List<string> _commands = [];

        public IReadOnlyList<string> Commands
        {
            get
            {
                lock (_commands)
                {
                    return _commands.ToArray();
                }
            }
        }

        public void Clear()
        {
            lock (_commands)
            {
                _commands.Clear();
            }
        }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("DELETE", StringComparison.OrdinalIgnoreCase) &&
                command.CommandText.Contains("open_iddict", StringComparison.Ordinal))
            {
                lock (_commands)
                {
                    _commands.Add(command.CommandText);
                }
            }

            return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}
