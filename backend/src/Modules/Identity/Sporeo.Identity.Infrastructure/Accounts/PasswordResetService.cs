// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Core.Passwords.Abstractions;
using Sporeo.Identity.Core.Email.Model;
using Sporeo.Identity.Infrastructure.Persistence;

namespace Sporeo.Identity.Infrastructure.Accounts;

/// <summary>
/// <see cref="IPasswordResetService"/> backed by ASP.NET Core Identity. The tokens come from
/// <see cref="DataProtectorTokenProvider{TUser}"/>: they are encrypted with the Data Protection keys of the database
/// and carry the security stamp, so a reset, or any other change of the stamp, spends them.
/// </summary>
internal sealed partial class PasswordResetService(
    UserManager<User> userManager,
    IdentityDbContext dbContext,
    IOptions<DataProtectionTokenProviderOptions> tokenOptions,
    ILogger<PasswordResetService> logger) : IPasswordResetService
{
    /// <summary>
    /// The request field the new password arrives in, which broken password rules are reported under.
    /// </summary>
    public const string NewPasswordField = "NewPassword";

    /// <inheritdoc />
    public async Task<EmailLinkTicket?> CreateTokenAsync(string email, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            return null;
        }

        // While confirmed addresses are required, a link is never sent to an address nobody has proven to own.
        if (userManager.Options.SignIn.RequireConfirmedEmail && !await userManager.IsEmailConfirmedAsync(user))
        {
            return null;
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(user);

        return EmailLinkTokens.CreateTicket(user, token, tokenOptions.Value.TokenLifespan);
    }

    /// <inheritdoc />
    public async Task<Result<AccountSummary>> ResetPasswordAsync(
        Guid userId,
        string token,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null || !EmailLinkTokens.TryDecode(token, out var decodedToken))
        {
            return Result.Failure<AccountSummary>(Errors.Account.InvalidResetToken);
        }

        // A wrong sign-in running at the same time collides on the concurrency stamp. It does not change the security
        // stamp, so the token stays valid and the reset is retried on fresh data.
        var reset = await IdentityConcurrency.TryWriteAsync(
            dbContext,
            user,
            () => userManager.ResetPasswordAsync(user, decodedToken, newPassword),
            "Resetting the password");

        if (!reset.Succeeded)
        {
            // Checked before the translator, which treats every code it does not know as a bug.
            return Result.Failure<AccountSummary>(
                reset.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.InvalidToken))
                    ? Errors.Account.InvalidResetToken
                    : IdentityErrorTranslator.Translate(reset, NewPasswordField));
        }

        // The link proves the owner has the mailbox, so the lockout earned by wrong guesses no longer applies.
        // Otherwise anyone who knows the address could keep the owner locked out even after a reset.
        // Only when there is something to clear: SetLockoutEndDateAsync fails on an account with the lockout disabled.
        if (await userManager.GetLockoutEndDateAsync(user) is not null)
        {
            await IdentityConcurrency.WriteAsync(
                dbContext,
                user,
                () => userManager.SetLockoutEndDateAsync(user, null),
                "Lifting the lockout");
        }

        if (await userManager.GetAccessFailedCountAsync(user) > 0)
        {
            await IdentityConcurrency.WriteAsync(
                dbContext,
                user,
                () => userManager.ResetAccessFailedCountAsync(user),
                "Resetting the failed sign-in count");
        }

        LogPasswordReset(user.Id);

        return Result.Success(new AccountSummary(user.Id, user.Email!));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Reset the password of user {UserId}.")]
    private partial void LogPasswordReset(Guid userId);
}
