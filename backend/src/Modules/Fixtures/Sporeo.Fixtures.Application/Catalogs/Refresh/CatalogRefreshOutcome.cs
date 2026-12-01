// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Application.Catalogs.Refresh;

/// <summary>
/// The outcome of a successful catalog refresh.
/// </summary>
public enum CatalogRefreshOutcome
{
    /// <summary>
    /// The catalog was fetched from the provider and cached.
    /// </summary>
    Refreshed,

    /// <summary>
    /// The provider was not called, as the <see cref="CatalogRefreshMode"/> allowed.
    /// </summary>
    Skipped
}
