// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Infrastructure.Integration.Providers;

/// <summary>
/// Client for fetching fixtures from a single external sports data provider.
/// Works only with the provider's own identifiers; translation from internal identifiers
/// is done by <see cref="ExternalProviderGateway"/>.
/// </summary>
internal interface IExternalProviderClient
{
    /// <summary>
    /// Gets the key of the provider served by this client.
    /// </summary>
    ExternalProviderKey ProviderKey { get; }

    /// <summary>
    /// Fetches near-term fixtures for the given external league identifier.
    /// </summary>
    /// <param name="providerLeagueId">The league identifier assigned by the external provider.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A successful result containing fixtures, or a failure when the provider call fails.</returns>
    Task<Result<IReadOnlyList<ExternalProviderFixtureDto>>> FetchShortTermFixturesAsync(
        string providerLeagueId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Fetches full-season fixtures for the given external league and season name.
    /// </summary>
    /// <param name="providerLeagueId">The league identifier assigned by the external provider.</param>
    /// <param name="seasonName">The season display name used by the provider.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A successful result containing fixtures, or a failure when the provider call fails.</returns>
    Task<Result<IReadOnlyList<ExternalProviderFixtureDto>>> FetchLongTermFixturesAsync(
        string providerLeagueId,
        string seasonName,
        CancellationToken cancellationToken = default);
}
