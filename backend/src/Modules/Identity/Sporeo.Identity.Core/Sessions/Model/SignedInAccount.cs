// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.Core.Sessions.Model;

/// <summary>
/// An account that may receive tokens.
/// </summary>
/// <param name="Id">The account identifier, used as the <c>sub</c> claim.</param>
/// <param name="Email">The e-mail address of the account.</param>
/// <param name="Roles">The roles of the account.</param>
/// <param name="SecurityStamp">
/// An opaque value that changes whenever the sessions of the account must end, e.g. after a password reset.
/// Stored in the refresh token and compared on every refresh.
/// </param>
public sealed record SignedInAccount(Guid Id, string Email, IReadOnlyCollection<string> Roles, string SecurityStamp);
