// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Location.Contracts.Search.Requests;

/// <summary>
/// Query parameters for resolving a selected location suggestion into coordinates.
/// </summary>
/// <param name="SessionToken">
/// The token of the search session that produced the suggestion. This request ends the session;
/// the client must generate a new token for the next search.
/// </param>
/// <param name="LanguageCode">The language of the returned address, for example <c>en</c> or <c>pl</c>. Defaults to the server setting.</param>
public sealed record GetLocationDetailsRequest(
    string? SessionToken,
    string? LanguageCode = null);
