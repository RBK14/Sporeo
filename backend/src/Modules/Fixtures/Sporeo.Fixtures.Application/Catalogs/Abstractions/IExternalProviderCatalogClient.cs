// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Application.Catalogs.Abstractions;

/// <summary>
/// Port for fetching the master catalog of sports and leagues from an external provider.
/// </summary>
public interface IExternalProviderCatalogClient
{
    /// <summary>
    /// Gets the key of the provider served by this client.
    /// </summary>
    ExternalProviderKey ProviderKey { get; }

    /// <summary>
    /// Fetches all available sports from the external provider.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A successful result containing the sports list, or a failure when the provider call fails.</returns>
    Task<Result<IReadOnlyList<ExternalProviderSportDto>>> FetchSportsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Fetches all available leagues from the external provider.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A successful result containing the leagues list, or a failure when the provider call fails.</returns>
    Task<Result<IReadOnlyList<ExternalProviderLeagueDto>>> FetchLeaguesAsync(CancellationToken cancellationToken = default);
}
