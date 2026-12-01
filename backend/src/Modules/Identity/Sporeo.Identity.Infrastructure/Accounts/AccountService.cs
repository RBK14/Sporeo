// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sporeo.BuildingBlocks.Application.Messaging;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Infrastructure.Persistence;
using Sporeo.Identity.Messaging.Contracts.Events;

namespace Sporeo.Identity.Infrastructure.Accounts;

/// <summary>
/// <see cref="IAccountService"/> backed by ASP.NET Core Identity.
/// </summary>
internal sealed class AccountService(
    UserManager<User> userManager,
    IdentityDbContext dbContext,
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<AccountService> logger) : IAccountService
{
    /// <inheritdoc />
    public async Task<AccountSummary?> FindByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByEmailAsync(email);

        return user is null ? null : new AccountSummary(user.Id, user.Email!);
    }

    /// <inheritdoc />
    public async Task<Result<Guid>> CreateAsync(NewAccount account, CancellationToken cancellationToken = default)
    {
        // UserManager saves after creating the user and again after adding the roles. The explicit transaction keeps
        // them together with the registration event, so a failure never leaves an account without its roles or
        // without its event, nor an event without its account. The retrying execution strategy allows
        // a user-initiated transaction only inside ExecuteAsync, which repeats the whole block on a transient error.
        var strategy = dbContext.Database.CreateExecutionStrategy();

        var result = await strategy.ExecuteAsync(async () =>
        {
            // Each attempt runs in a fresh scope. The bus outbox keeps its state per scope (the outbox it has added
            // to the DbContext), so an attempt that reused the scope of a failed one would save a message whose
            // outbox was rolled back. A new scope also brings a new DbContext and UserManager without tracked leftovers.
            await using var scope = scopeFactory.CreateAsyncScope();
            return await CreateInScopeAsync(scope.ServiceProvider, account, cancellationToken);
        });

        if (result.IsSuccess)
        {
            logger.LogInformation("Created account {UserId}.", result.Value);
        }

        return result;
    }

    private async Task<Result<Guid>> CreateInScopeAsync(
        IServiceProvider services,
        NewAccount account,
        CancellationToken cancellationToken)
    {
        var attemptDbContext = services.GetRequiredService<IdentityDbContext>();
        var attemptUserManager = services.GetRequiredService<UserManager<User>>();
        var eventBus = services.GetRequiredService<IEventBus>();

        await using var transaction = await attemptDbContext.Database.BeginTransactionAsync(cancellationToken);

        var user = new User
        {
            UserName = account.Email,
            Email = account.Email,
            EmailConfirmed = account.EmailConfirmed
        };

        IdentityResult created;
        try
        {
            created = account.Password is null
                ? await attemptUserManager.CreateAsync(user)
                : await attemptUserManager.CreateAsync(user, account.Password);
        }
        catch (DbUpdateException exception) when (PostgresErrors.IsUniqueKeyViolation(exception))
        {
            // The user validator checks the address before saving, so only a concurrent create of the same address
            // gets here: both pass the check, and the unique index rejects the second. That is the same outcome.
            return Result.Failure<Guid>(Errors.Account.EmailTaken);
        }

        if (!created.Succeeded)
        {
            return Result.Failure<Guid>(IdentityErrorTranslator.Translate(created));
        }

        var rolesAdded = await attemptUserManager.AddToRolesAsync(user, account.Roles);
        if (!rolesAdded.Succeeded)
        {
            // Disposing the transaction without a commit rolls the new account back.
            return Result.Failure<Guid>(IdentityErrorTranslator.Translate(rolesAdded));
        }

        // The bus outbox only adds the message to the change tracker, and UserManager has saved already,
        // so the message needs a save of its own before the commit. The account id is the message id:
        // a consumer recognizes the event when the outbox delivers it again.
        await eventBus.PublishAsync(
            new UserRegisteredIntegrationEvent(user.Id, user.Email!, account.DisplayName, timeProvider.GetUtcNow()),
            user.Id,
            cancellationToken);
        await attemptDbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return Result.Success(user.Id);
    }
}
