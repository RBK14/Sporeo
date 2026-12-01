// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Location.Core.Search.Model;

namespace Sporeo.Location.Core.Search.Abstractions;

/// <summary>
/// Port for searching cities and regions as the user types and resolving the selected one into coordinates.
/// Calls of one search share a client generated session token: any number of
/// <see cref="AutocompleteAsync"/> calls followed by one <see cref="GetPlaceDetailsAsync"/> call, which ends the session.
/// </summary>
public interface ISearchService
{
    /// <summary>
    /// Suggests cities and regions matching the text typed by the user.
    /// </summary>
    /// <param name="input">The text typed by the user.</param>
    /// <param name="sessionToken">The token of the current search session.</param>
    /// <param name="languageCode">The language of the suggestions, or <see langword="null"/> for the configured default.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The suggestions, possibly empty, or a typed failure.</returns>
    Task<Result<IReadOnlyList<PlaceSuggestion>>> AutocompleteAsync(
        string input,
        string sessionToken,
        string? languageCode,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Resolves a suggested place into its coordinates and ends the search session.
    /// </summary>
    /// <param name="placeId">The place identifier from a suggestion.</param>
    /// <param name="sessionToken">The token of the search session that produced the suggestion.</param>
    /// <param name="languageCode">The language of the address, or <see langword="null"/> for the configured default.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The place details with coordinates, or a typed failure.</returns>
    Task<Result<PlaceDetails>> GetPlaceDetailsAsync(
        string placeId,
        string sessionToken,
        string? languageCode,
        CancellationToken cancellationToken = default);
}
