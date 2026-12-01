// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Application.Catalogs.Refresh;

/// <summary>
/// Why the provider catalog is being refreshed, which decides whether the refresh may be skipped.
/// </summary>
public enum CatalogRefreshMode
{
    /// <summary>
    /// The periodic refresh. Always calls the provider.
    /// </summary>
    Scheduled,

    /// <summary>
    /// The refresh on worker start. Skipped when the catalog is already cached.
    /// </summary>
    IfEmpty,

    /// <summary>
    /// The refresh requested by an administrator. Skipped within the cooldown after the last call to the provider,
    /// failed or not, so repeated requests do not spend the request budget of the provider.
    /// </summary>
    Manual
}
