// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Location.Core.Search.Abstractions;
using Sporeo.Location.Core.Search.Model;

namespace Sporeo.Location.Core.Search.Queries.AutocompleteLocations;

internal sealed class AutocompleteLocationsQueryHandler(ISearchService searchService)
    : IQueryHandler<AutocompleteLocationsQuery, IReadOnlyList<PlaceSuggestion>>
{
    public Task<Result<IReadOnlyList<PlaceSuggestion>>> Handle(
        AutocompleteLocationsQuery request,
        CancellationToken cancellationToken) =>
        searchService.AutocompleteAsync(
            request.Input.Trim(),
            request.SessionToken,
            request.LanguageCode,
            cancellationToken);
}
