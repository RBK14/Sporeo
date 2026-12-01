// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.Core.Administrators.Model;

/// <summary>
/// The outcome of creating an administrator account.
/// </summary>
/// <param name="UserId">The identifier of the new account.</param>
/// <param name="InvitationSent">
/// Whether the e-mail with the link that sets the password was delivered. The account exists either way; without the
/// e-mail its owner asks for a link through the password reset.
/// </param>
public sealed record CreatedAdministrator(Guid UserId, bool InvitationSent);
