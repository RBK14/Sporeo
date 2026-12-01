// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.Fixtures.Application.Catalogs.Refresh;

/// <summary>
/// Loads the sports and leagues catalog of the external provider into the cache read by the admin catalog.
/// </summary>
/// <remarks>
/// Calls the external provider, so only the worker registers it; the API only reads the cache.
/// </remarks>
public interface ICatalogRefresher
{
    /// <summary>
    /// Refreshes the cached catalog, unless <paramref name="mode"/> allows skipping it.
    /// </summary>
    /// <param name="mode">Why the catalog is being refreshed.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// Whether the catalog was refreshed or skipped, or the error of the provider; on an error the cached catalog
    /// stays as it was.
    /// </returns>
    Task<Result<CatalogRefreshOutcome>> RefreshAsync(CatalogRefreshMode mode, CancellationToken cancellationToken);
}
