// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Core.Email.Model;

namespace Sporeo.Identity.Core.Passwords.Abstractions;

/// <summary>
/// Issues and redeems password reset tokens. The implementation hides the account store and the token protection,
/// so Core does not depend on ASP.NET Core Identity or Data Protection.
/// </summary>
public interface IPasswordResetService
{
    /// <summary>
    /// Issues a password reset token for the account that uses the address.
    /// </summary>
    /// <param name="email">The e-mail address of the account.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// The token, or <see langword="null"/> when no account uses the address or, while confirmed addresses are
    /// required, the address is not confirmed yet.
    /// </returns>
    Task<EmailLinkTicket?> CreateTokenAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets a new password with a password reset token. It changes the security stamp, so the token cannot be used
    /// again and refresh tokens issued before stop working, and it lifts a lockout.
    /// </summary>
    /// <param name="userId">The account identifier from the link.</param>
    /// <param name="token">The token from the link, encoded for a URL.</param>
    /// <param name="newPassword">The new password.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// The account, <see cref="Common.Errors.Account.InvalidResetToken"/> when the token is not valid for it, or a
    /// <see cref="ValidationError"/> with errors of the <c>NewPassword</c> field when the password breaks the rules.
    /// </returns>
    Task<Result<AccountSummary>> ResetPasswordAsync(
        Guid userId,
        string token,
        string newPassword,
        CancellationToken cancellationToken = default);
}
