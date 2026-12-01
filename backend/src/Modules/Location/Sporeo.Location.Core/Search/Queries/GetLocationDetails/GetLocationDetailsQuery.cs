// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Location.Core.Search.Model;

namespace Sporeo.Location.Core.Search.Queries.GetLocationDetails;

/// <summary>
/// Query that resolves a suggested place into its coordinates and ends the search session.
/// </summary>
/// <param name="PlaceId">The place identifier from a suggestion.</param>
/// <param name="SessionToken">The token of the search session that produced the suggestion.</param>
/// <param name="LanguageCode">The language of the address, or <see langword="null"/> for the configured default.</param>
public sealed record GetLocationDetailsQuery(
    string PlaceId,
    string SessionToken,
    string? LanguageCode) : IQuery<PlaceDetails>;
