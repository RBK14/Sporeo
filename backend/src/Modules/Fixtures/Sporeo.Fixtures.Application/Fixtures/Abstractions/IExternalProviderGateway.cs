// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Abstractions;

/// <summary>
/// Outbound translation layer to external fixture providers. Mirrors the provider client one to one,
/// but takes internal identifiers: the gateway resolves the league's provider identity and calls the client
/// that serves it, so callers never handle provider identifiers.
/// </summary>
public interface IExternalProviderGateway
{
    /// <summary>
    /// Fetches near-term fixtures of a league from the provider the league is linked to.
    /// </summary>
    /// <param name="leagueId">The internal league identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// The fetched fixtures, or a failure when the league is missing, is not linked to a provider,
    /// its provider has no registered client, or the provider call fails. Provider errors are returned unchanged.
    /// </returns>
    Task<Result<IReadOnlyList<ExternalProviderFixtureDto>>> FetchShortTermFixturesAsync(
        LeagueId leagueId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Fetches full-season fixtures of a league from the provider the league is linked to.
    /// </summary>
    /// <param name="leagueId">The internal league identifier.</param>
    /// <param name="seasonName">The season display name, shared with the provider.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// The fetched fixtures, or a failure when the league is missing, is not linked to a provider,
    /// its provider has no registered client, or the provider call fails. Provider errors are returned unchanged.
    /// </returns>
    Task<Result<IReadOnlyList<ExternalProviderFixtureDto>>> FetchLongTermFixturesAsync(
        LeagueId leagueId,
        string seasonName,
        CancellationToken cancellationToken = default);
}
