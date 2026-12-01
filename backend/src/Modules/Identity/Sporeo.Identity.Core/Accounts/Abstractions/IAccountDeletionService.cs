// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts.Model;

namespace Sporeo.Identity.Core.Accounts.Abstractions;

/// <summary>
/// Deletes accounts for good. The implementation hides the account store, so Core does not depend on
/// ASP.NET Core Identity.
/// </summary>
public interface IAccountDeletionService
{
    /// <summary>
    /// Checks the password of an account before it is deleted and counts a failed attempt towards the lockout,
    /// so a stolen access token is no way to guess the password. An account without a password (created by the
    /// administrator CLI and never set up) never passes; it sets a password first.
    /// </summary>
    /// <param name="userId">The account identifier.</param>
    /// <param name="password">The current password of the account.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// The account, <see langword="null"/> when it does not exist (deleted already),
    /// <see cref="Common.Errors.Account.IncorrectPassword"/> when the password is wrong, or
    /// <see cref="Common.Errors.SignIn.LockedOut"/> when the account is locked out.
    /// </returns>
    Task<Result<AccountSummary?>> VerifyPasswordAsync(
        Guid userId,
        string password,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the account with its roles and every token and authorization it was issued, and records
    /// <c>UserDeletedIntegrationEvent</c> for delivery. Either all of it is saved or nothing is. The last
    /// administrator is never deleted (<see cref="Administrators.AdministratorRules.CanRemoveAdministrator"/>,
    /// checked in the same transaction).
    /// </summary>
    /// <param name="userId">The account identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// <see langword="true"/> when the account was deleted, <see langword="false"/> when it did not exist, or
    /// <see cref="Common.Errors.Account.LastAdministrator"/> when no other administrator would remain.
    /// </returns>
    Task<Result<bool>> DeleteAsync(Guid userId, CancellationToken cancellationToken = default);
}
