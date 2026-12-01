// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.Core.Sessions.Abstractions;

/// <summary>
/// Ends the sessions of an account. The implementation hides the token store,
/// so Core does not depend on OpenIddict or ASP.NET Core Identity.
/// </summary>
public interface ISessionRevoker
{
    /// <summary>
    /// Ends every session of an account on every device: no refresh token issued so far can be used again.
    /// Access tokens already issued stay valid until they expire.
    /// </summary>
    /// <param name="userId">The account identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that completes when the sessions have ended. An account that does not exist has no sessions,
    /// so it completes as well.
    /// </returns>
    Task RevokeAllAsync(Guid userId, CancellationToken cancellationToken = default);
}
