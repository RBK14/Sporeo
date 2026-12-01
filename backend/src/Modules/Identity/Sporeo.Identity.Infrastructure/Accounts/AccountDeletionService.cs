// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenIddict.EntityFrameworkCore.Models;
using Sporeo.BuildingBlocks.Application.Messaging;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Core.Administrators;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Infrastructure.Persistence;
using Sporeo.Identity.Messaging.Contracts.Events;

namespace Sporeo.Identity.Infrastructure.Accounts;

/// <summary>
/// <see cref="IAccountDeletionService"/> backed by ASP.NET Core Identity and the OpenIddict token store.
/// </summary>
internal sealed partial class AccountDeletionService(
    UserManager<User> userManager,
    AccountPasswordVerifier passwordVerifier,
    IdentityDbContext dbContext,
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<AccountDeletionService> logger) : IAccountDeletionService
{
    // The foreign key of a token to its authorization, a shadow property of the OpenIddict mapping.
    private const string AuthorizationIdProperty = "AuthorizationId";

    /// <inheritdoc />
    public async Task<Result<AccountSummary?>> VerifyPasswordAsync(
        Guid userId,
        string password,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return Result.Success<AccountSummary?>(null);
        }

        return await passwordVerifier.VerifyAsync(user, password) switch
        {
            PasswordVerification.Valid => Result.Success<AccountSummary?>(new AccountSummary(user.Id, user.Email!)),
            PasswordVerification.LockedOut => Result.Failure<AccountSummary?>(Errors.SignIn.LockedOut),
            _ => Result.Failure<AccountSummary?>(Errors.Account.IncorrectPassword)
        };
    }

    /// <inheritdoc />
    public async Task<Result<bool>> DeleteAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        // The token entries, the account and the deletion event share one transaction, so a failure never leaves
        // an account without its event, nor an event for an account that still exists. The transaction is
        // serializable for the last administrator check, the same way as revoking the role: when two deletions or
        // revocations running at the same time each remove an administrator the other counted, PostgreSQL aborts one
        // with a serialization failure (40001), possibly only at the commit, and the retrying execution strategy runs
        // it again in a fresh scope. Sign-ins and refreshes run at read committed and are never aborted by it.
        var strategy = dbContext.Database.CreateExecutionStrategy();

        var result = await strategy.ExecuteAsync(async () =>
        {
            // Each attempt runs in a fresh scope. The bus outbox keeps its state per scope, so an attempt that reused
            // the scope of a failed one would save a message whose outbox was rolled back.
            await using var scope = scopeFactory.CreateAsyncScope();
            return await DeleteInScopeAsync(scope.ServiceProvider, userId, cancellationToken);
        });

        if (result.IsSuccess && result.Value)
        {
            LogDeleted(userId);
        }

        return result;
    }

    private async Task<Result<bool>> DeleteInScopeAsync(
        IServiceProvider services,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var attemptDbContext = services.GetRequiredService<IdentityDbContext>();
        var attemptUserManager = services.GetRequiredService<UserManager<User>>();
        var eventBus = services.GetRequiredService<IEventBus>();

        await using var transaction = await attemptDbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var user = await attemptUserManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return false;
        }

        if (await attemptUserManager.IsInRoleAsync(user, Roles.Admin))
        {
            var administrators = await AdministratorCount.CountAsync(attemptDbContext, attemptUserManager, cancellationToken);
            if (!AdministratorRules.CanRemoveAdministrator(administrators))
            {
                // Disposing the transaction without a commit rolls it back and changes nothing.
                return Result.Failure<bool>(Errors.Account.LastAdministrator);
            }
        }

        await DeleteTokenEntriesAsync(attemptDbContext, userId.ToString(), cancellationToken);

        // The user roles, claims, logins and tokens of ASP.NET Core Identity go with the account by cascade.
        // Deleting checks the concurrency stamp, which a parallel failed sign-in may change.
        var deleted = await IdentityConcurrency.TryWriteAsync(
            attemptDbContext,
            user,
            () => attemptUserManager.DeleteAsync(user),
            "Deleting the account");
        if (!deleted.Succeeded)
        {
            return Result.Failure<bool>(IdentityErrorTranslator.Translate(deleted));
        }

        // UserManager has saved already, so the message needs a save of its own before the commit. Its identifier
        // is new rather than the account id, which identifies the registration event (see the event's remarks);
        // the attempts that fail are rolled back, so only one is ever saved.
        var deletedAt = timeProvider.GetUtcNow();
        await eventBus.PublishAsync(
            new UserDeletedIntegrationEvent(userId, deletedAt),
            Guid.CreateVersion7(deletedAt),
            cancellationToken);
        await attemptDbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    // The entries are deleted rather than revoked, because they may hold the claims of the account. The tokens go
    // first, those of the authorizations included, as they reference them. Each bulk delete has a predicate one index
    // serves. Under the serializable transaction PostgreSQL records what each statement read as predicate (SIREAD)
    // locks: an index lookup locks only the entries of this subject, while a scan locks the whole table, which makes
    // every concurrent serializable deletion conflict with this one, so one of them fails with 40001 although they
    // share no rows. The locks block nobody and read-committed sign-ins and refreshes ignore them, but needless
    // conflicts mean needless retries, so the predicates stay apart rather than joined with OR.
    private static async Task DeleteTokenEntriesAsync(
        IdentityDbContext context,
        string subject,
        CancellationToken cancellationToken)
    {
        var tokens = context.Set<OpenIddictEntityFrameworkCoreToken<Guid>>();
        var authorizations = context.Set<OpenIddictEntityFrameworkCoreAuthorization<Guid>>()
            .Where(authorization => authorization.Subject == subject);

        await tokens
            .Where(token => token.Subject == subject)
            .ExecuteDeleteAsync(cancellationToken);

        // The tokens of the authorizations that carry no subject of their own.
        var authorizationIds = authorizations.Select(authorization => (Guid?)authorization.Id);
        await tokens
            .Where(token => authorizationIds.Contains(EF.Property<Guid?>(token, AuthorizationIdProperty)))
            .ExecuteDeleteAsync(cancellationToken);

        await authorizations.ExecuteDeleteAsync(cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Deleted account {UserId}.")]
    private partial void LogDeleted(Guid userId);
}
