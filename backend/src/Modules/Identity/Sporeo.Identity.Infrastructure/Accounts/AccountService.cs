using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Sporeo.BuildingBlocks.Application.Messaging.EventBus;
using Sporeo.BuildingBlocks.Domain.Results;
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
    IEventBus eventBus,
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
            // Also drops the outbox message of a failed attempt, so a retry records the event only once.
            dbContext.ChangeTracker.Clear();

            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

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
                    ? await userManager.CreateAsync(user)
                    : await userManager.CreateAsync(user, account.Password);
            }
            catch (DbUpdateException exception) when (SqlServerErrors.IsUniqueKeyViolation(exception))
            {
                // The user validator checks the address before saving, so only a concurrent create of the same address
                // gets here: both pass the check, and the unique index rejects the second. That is the same outcome.
                // The rejected user stays tracked; clearing it keeps a later save in this scope from inserting it again.
                dbContext.ChangeTracker.Clear();
                return Result.Failure<Guid>(Errors.Account.EmailTaken);
            }

            if (!created.Succeeded)
            {
                return Result.Failure<Guid>(IdentityErrorTranslator.Translate(created));
            }

            var rolesAdded = await userManager.AddToRolesAsync(user, account.Roles);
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
            await dbContext.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return Result.Success(user.Id);
        });

        if (result.IsSuccess)
        {
            logger.LogInformation("Created account {UserId}.", result.Value);
        }

        return result;
    }
}
