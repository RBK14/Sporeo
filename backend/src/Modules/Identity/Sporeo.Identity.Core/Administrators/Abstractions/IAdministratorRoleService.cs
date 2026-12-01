// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.Identity.Core.Administrators.Abstractions;

/// <summary>
/// Grants and revokes the <c>Admin</c> role. The implementation hides the account store, so Core does not depend on
/// ASP.NET Core Identity.
/// </summary>
/// <remarks>
/// Only the administrator CLI uses it: no HTTP endpoint ever changes the role.
/// </remarks>
public interface IAdministratorRoleService
{
    /// <summary>
    /// Grants the <c>Admin</c> role. The password and the sessions stay as they are; the role reaches the tokens on
    /// the next refresh.
    /// </summary>
    /// <param name="userId">The account identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// <see langword="true"/> when the role was granted, <see langword="false"/> when the account had it already,
    /// or <see cref="Common.Errors.Account.NotFound"/> when the account does not exist.
    /// </returns>
    Task<Result<bool>> GrantAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Revokes the <c>Admin</c> role unless the account is the last administrator
    /// (<see cref="AdministratorRules.CanRemoveAdministrator"/>, checked in the same transaction).
    /// It does not end the sessions; the caller does that.
    /// </summary>
    /// <param name="userId">The account identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// <see langword="true"/> when the role was revoked, <see langword="false"/> when the account did not have it,
    /// <see cref="Common.Errors.Account.NotFound"/> when the account does not exist, or
    /// <see cref="Common.Errors.Account.LastAdministrator"/> when no other administrator would remain.
    /// </returns>
    Task<Result<bool>> RevokeAsync(Guid userId, CancellationToken cancellationToken = default);
}
