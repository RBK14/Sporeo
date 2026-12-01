// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.Core.Administrators.Model;

/// <summary>
/// The outcome of granting or revoking the <c>Admin</c> role.
/// </summary>
/// <param name="UserId">The account identifier.</param>
/// <param name="Changed">
/// Whether the role changed; <see langword="false"/> when the account already was in the requested state.
/// </param>
public sealed record AdministratorChange(Guid UserId, bool Changed);
