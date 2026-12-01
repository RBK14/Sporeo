// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Email.Model;

namespace Sporeo.Identity.Core.EmailConfirmation.Abstractions;

/// <summary>
/// Issues and redeems e-mail confirmation tokens. The implementation hides the account store and the token protection,
/// so Core does not depend on ASP.NET Core Identity or Data Protection.
/// </summary>
public interface IEmailConfirmationService
{
    /// <summary>
    /// Issues an e-mail confirmation token for the account.
    /// </summary>
    /// <param name="userId">The account identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// The token, or <see langword="null"/> when the account no longer exists or its address is confirmed already.
    /// </returns>
    Task<EmailLinkTicket?> CreateTokenAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Issues an e-mail confirmation token for the account that uses the address.
    /// </summary>
    /// <param name="email">The e-mail address of the account.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// The token, or <see langword="null"/> when no account uses the address or it is confirmed already.
    /// </returns>
    Task<EmailLinkTicket?> CreateTokenAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Confirms the e-mail address of the account with an e-mail confirmation token. A valid token of an account that
    /// is confirmed already succeeds again, so a link followed twice is no error.
    /// </summary>
    /// <param name="userId">The account identifier from the link.</param>
    /// <param name="token">The token from the link, encoded for a URL.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// Success, or <see cref="Common.Errors.Account.InvalidConfirmationToken"/> when the token is not valid for the account.
    /// </returns>
    Task<Result> ConfirmAsync(Guid userId, string token, CancellationToken cancellationToken = default);
}
