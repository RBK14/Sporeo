// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Sessions.Model;

namespace Sporeo.Identity.Core.Sessions.Abstractions;

/// <summary>
/// Checks whether an account may receive tokens. The implementation hides the account store,
/// so Core does not depend on ASP.NET Core Identity.
/// </summary>
public interface IAccountSignInService
{
    /// <summary>
    /// Checks the password of an account and counts a failed attempt towards the lockout.
    /// </summary>
    /// <param name="email">The e-mail address of the account.</param>
    /// <param name="password">The password to check.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// The account with all its roles, <see cref="Common.Errors.SignIn.InvalidCredentials"/> when the account
    /// does not exist or the password is wrong, <see cref="Common.Errors.SignIn.LockedOut"/> when the account
    /// is locked out, or <see cref="Common.Errors.SignIn.EmailNotConfirmed"/> when the password is right but
    /// confirmed addresses are required and this one is not confirmed yet.
    /// </returns>
    Task<Result<SignedInAccount>> CheckPasswordAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks that the session of a refresh token is still valid and reads the current roles of its account.
    /// </summary>
    /// <param name="userId">The account identifier from the refresh token.</param>
    /// <param name="securityStamp">The security stamp from the refresh token.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// The account with all its current roles, or <see cref="Common.Errors.SignIn.SessionExpired"/> when
    /// the account no longer exists or its security stamp has changed, or
    /// <see cref="Common.Errors.SignIn.EmailNotConfirmed"/> when confirmed addresses are required and this one is not
    /// confirmed, e.g. for a session that began before the requirement was turned on. A lockout after failed sign-ins
    /// does not end the session: it only stops new sign-ins.
    /// </returns>
    Task<Result<SignedInAccount>> GetActiveAccountAsync(
        Guid userId,
        string securityStamp,
        CancellationToken cancellationToken = default);
}
