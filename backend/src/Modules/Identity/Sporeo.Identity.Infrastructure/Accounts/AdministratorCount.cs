// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Infrastructure.Persistence;

namespace Sporeo.Identity.Infrastructure.Accounts;

/// <summary>
/// Counts the accounts in the <c>Admin</c> role for <c>AdministratorRules.CanRemoveAdministrator</c>.
/// </summary>
internal static class AdministratorCount
{
    /// <summary>
    /// Counts the user roles instead of loading the accounts, as <c>GetUsersInRoleAsync</c> would. Run it in the
    /// serializable transaction of the change: PostgreSQL records what the count read, and when a parallel change
    /// removes another administrator after reading the same count, it aborts one of the two transactions with a
    /// serialization failure instead of letting both remove an administrator.
    /// </summary>
    /// <param name="context">The context of the transaction.</param>
    /// <param name="manager">The account manager that normalizes the role name.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>How many accounts have the <c>Admin</c> role.</returns>
    public static Task<int> CountAsync(
        IdentityDbContext context,
        UserManager<User> manager,
        CancellationToken cancellationToken)
    {
        var normalizedRole = manager.NormalizeName(Roles.Admin);

        return context.UserRoles.CountAsync(
            userRole => context.Roles.Any(role => role.Id == userRole.RoleId && role.NormalizedName == normalizedRole),
            cancellationToken);
    }
}
