// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Location.Core.Search.Model;

/// <summary>
/// A place suggested by the search provider for the text typed by the user.
/// </summary>
/// <param name="PlaceId">The provider place identifier, used to get the place details.</param>
/// <param name="Text">The full suggestion text, for example <c>Kraków, Polska</c>.</param>
/// <param name="MainText">The main part of the suggestion, for example <c>Kraków</c>.</param>
/// <param name="SecondaryText">The disambiguating part of the suggestion, for example <c>Polska</c>, if any.</param>
public sealed record PlaceSuggestion(
    string PlaceId,
    string Text,
    string MainText,
    string? SecondaryText);
