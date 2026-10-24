using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Administrators;
using Sporeo.Identity.Core.Administrators.Abstractions;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Infrastructure.Common;
using Sporeo.Identity.Infrastructure.Persistence;

namespace Sporeo.Identity.Infrastructure.Accounts;

/// <summary>
/// <see cref="IAdministratorRoleService"/> backed by ASP.NET Core Identity.
/// </summary>
internal sealed partial class AdministratorRoleService(
    UserManager<User> userManager,
    IdentityDbContext dbContext,
    IServiceScopeFactory scopeFactory,
    ILogger<AdministratorRoleService> logger) : IAdministratorRoleService
{
    /// <inheritdoc />
    public async Task<Result<bool>> GrantAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return Result.Failure<bool>(Errors.Account.NotFound);
        }

        if (await userManager.IsInRoleAsync(user, Roles.Admin))
        {
            return false;
        }

        IdentityResult added;
        try
        {
            // Adding a role also writes the concurrency stamp of the account, which a parallel sign-in may change.
            added = await IdentityConcurrency.TryWriteAsync(
                dbContext,
                user,
                () => userManager.AddToRoleAsync(user, Roles.Admin),
                "Granting the Admin role");
        }
        catch (DbUpdateException exception) when (SqlServerErrors.IsUniqueKeyViolation(exception))
        {
            // A parallel grant got there first: both passed the check, and the key of the user role rejected this one.
            return false;
        }

        if (!added.Succeeded)
        {
            return Result.Failure<bool>(IdentityErrorTranslator.Translate(added));
        }

        LogGranted(userId);

        return true;
    }

    /// <inheritdoc />
    public async Task<Result<bool>> RevokeAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        // The count of administrators and the removal share a serializable transaction. Two revocations running at
        // the same time both read the count under range locks, so their removals deadlock; SQL Server rolls one back,
        // and the retrying execution strategy runs it again, now seeing that only one administrator is left.
        var strategy = dbContext.Database.CreateExecutionStrategy();

        var result = await strategy.ExecuteAsync(async () =>
        {
            // Each attempt runs in a fresh scope, so a retry starts without the entities tracked by the failed one.
            await using var scope = scopeFactory.CreateAsyncScope();
            return await RevokeInScopeAsync(scope.ServiceProvider, userId, cancellationToken);
        });

        if (result.IsSuccess && result.Value)
        {
            LogRevoked(userId);
        }

        return result;
    }

    private static async Task<Result<bool>> RevokeInScopeAsync(
        IServiceProvider services,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var attemptDbContext = services.GetRequiredService<IdentityDbContext>();
        var attemptUserManager = services.GetRequiredService<UserManager<User>>();

        await using var transaction = await attemptDbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var user = await attemptUserManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return Result.Failure<bool>(Errors.Account.NotFound);
        }

        if (!await attemptUserManager.IsInRoleAsync(user, Roles.Admin))
        {
            return false;
        }

        var administrators = await CountAdministratorsAsync(attemptDbContext, attemptUserManager, cancellationToken);
        if (!AdministratorRules.CanRemoveAdministrator(administrators))
        {
            // Disposing the transaction without a commit releases the locks and changes nothing.
            return Result.Failure<bool>(Errors.Account.LastAdministrator);
        }

        var removed = await IdentityConcurrency.TryWriteAsync(
            attemptDbContext,
            user,
            () => attemptUserManager.RemoveFromRoleAsync(user, Roles.Admin),
            "Revoking the Admin role");
        if (!removed.Succeeded)
        {
            return Result.Failure<bool>(IdentityErrorTranslator.Translate(removed));
        }

        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    // Counts the user roles instead of loading the accounts, as GetUsersInRoleAsync would.
    private static Task<int> CountAdministratorsAsync(
        IdentityDbContext context,
        UserManager<User> manager,
        CancellationToken cancellationToken)
    {
        var normalizedRole = manager.NormalizeName(Roles.Admin);

        return context.UserRoles.CountAsync(
            userRole => context.Roles.Any(role => role.Id == userRole.RoleId && role.NormalizedName == normalizedRole),
            cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Granted the Admin role to user {UserId}.")]
    private partial void LogGranted(Guid userId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Revoked the Admin role of user {UserId}.")]
    private partial void LogRevoked(Guid userId);
}
