// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Location.Core.Search.Abstractions;
using Sporeo.Location.Core.Search.Model;

namespace Sporeo.Location.Core.Search.Queries.GetLocationDetails;

internal sealed class GetLocationDetailsQueryHandler(ISearchService searchService)
    : IQueryHandler<GetLocationDetailsQuery, PlaceDetails>
{
    public Task<Result<PlaceDetails>> Handle(
        GetLocationDetailsQuery request,
        CancellationToken cancellationToken) =>
        searchService.GetPlaceDetailsAsync(
            request.PlaceId,
            request.SessionToken,
            request.LanguageCode,
            cancellationToken);
}
