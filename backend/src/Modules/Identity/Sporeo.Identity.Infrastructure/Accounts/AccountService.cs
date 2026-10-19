using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Infrastructure.Persistence;

namespace Sporeo.Identity.Infrastructure.Accounts;

/// <summary>
/// <see cref="IAccountService"/> backed by ASP.NET Core Identity.
/// </summary>
internal sealed class AccountService(UserManager<User> userManager, IdentityDbContext dbContext) : IAccountService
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
        // them together, so a failure never leaves an account without its roles. The retrying execution strategy
        // allows a user-initiated transaction only inside ExecuteAsync, which repeats the whole block on a transient error.
        var strategy = dbContext.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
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

            await transaction.CommitAsync(cancellationToken);

            return Result.Success(user.Id);
        });
    }
}
