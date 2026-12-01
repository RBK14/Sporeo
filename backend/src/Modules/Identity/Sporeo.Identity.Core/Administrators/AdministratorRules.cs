// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.Core.Administrators;

/// <summary>
/// Rules that keep the platform administrable.
/// </summary>
public static class AdministratorRules
{
    /// <summary>
    /// Decides whether an account may stop being an administrator: by losing the role or by being deleted.
    /// The platform must always keep at least one administrator, because only the CLI can create another one.
    /// </summary>
    /// <remarks>
    /// The count must be read in the same transaction as the change, so two changes running at the same time cannot
    /// both see another administrator and leave none.
    /// </remarks>
    /// <param name="administratorCount">How many accounts have the <c>Admin</c> role, the one that changes included.</param>
    /// <returns><see langword="true"/> when another administrator remains after the change.</returns>
    public static bool CanRemoveAdministrator(int administratorCount) => administratorCount > 1;
}
