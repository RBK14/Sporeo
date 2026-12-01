// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.Identity;
using Sporeo.Identity.Infrastructure.Persistence;

namespace Sporeo.Identity.Infrastructure.Accounts;

/// <summary>
/// The outcome of <see cref="AccountPasswordVerifier.VerifyAsync"/>.
/// </summary>
internal enum PasswordVerification
{
    /// <summary>The password is right.</summary>
    Valid,

    /// <summary>The password is wrong; the attempt was counted.</summary>
    Incorrect,

    /// <summary>The account is locked out, before the check or by this attempt.</summary>
    LockedOut
}

/// <summary>
/// Checks the password of an account the way <c>SignInManager.CheckPasswordSignInAsync</c> does: a locked-out account
/// is rejected before the check, a wrong password counts towards the lockout and a right one resets the count.
/// Shared by every operation the password confirms, so none of them lets guessing get past the lockout.
/// </summary>
internal sealed class AccountPasswordVerifier(UserManager<User> userManager, IdentityDbContext dbContext)
{
    /// <summary>
    /// Checks the password of the account.
    /// </summary>
    /// <param name="user">The account, tracked by the scoped <see cref="IdentityDbContext"/>.</param>
    /// <param name="password">The password to check.</param>
    /// <returns>Whether the password is right, wrong, or cannot be checked during a lockout.</returns>
    public async Task<PasswordVerification> VerifyAsync(User user, string password)
    {
        // A locked-out account is rejected before the password check, so guessing goes on failing during the lockout.
        if (await userManager.IsLockedOutAsync(user))
        {
            return PasswordVerification.LockedOut;
        }

        if (await userManager.CheckPasswordAsync(user, password))
        {
            if (await userManager.GetAccessFailedCountAsync(user) > 0)
            {
                await userManager.ResetAccessFailedCountAsync(user);
            }

            return PasswordVerification.Valid;
        }

        await RecordFailedAttemptAsync(user);

        return await userManager.IsLockedOutAsync(user) ? PasswordVerification.LockedOut : PasswordVerification.Incorrect;
    }

    // Parallel wrong guesses for one account collide on its concurrency stamp. A collision is retried on fresh data,
    // because an attempt that is silently not counted would let parallel guessing get past the lockout.
    // The rate limits keep one client far below the retry limit.
    private Task RecordFailedAttemptAsync(User user) =>
        IdentityConcurrency.WriteAsync(
            dbContext,
            user,
            () => userManager.AccessFailedAsync(user),
            "Recording a failed password check");
}
