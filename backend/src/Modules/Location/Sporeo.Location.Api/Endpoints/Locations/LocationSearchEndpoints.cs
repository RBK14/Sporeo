// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MediatR;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.Location.Api.Extensions;
using Sporeo.Location.Api.RateLimiting;
using Sporeo.Location.Contracts.Search.Requests;
using Sporeo.Location.Contracts.Search.Responses;
using Sporeo.Location.Core.Search.Queries.AutocompleteLocations;
using Sporeo.Location.Core.Search.Queries.GetLocationDetails;

namespace Sporeo.Location.Api.Endpoints.Locations;

public sealed class LocationSearchEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/v1/locations")
            .WithTags("Locations");

        group.MapGet("autocomplete", AutocompleteLocationsAsync)
            .WithName("AutocompleteLocations")
            .WithSummary("Suggests cities and regions for the text typed by the user.")
            .WithDescription("Returns city and region suggestions within one search session. Send the same client generated " +
                "session token with every suggestion request of a search and with the final details request.")
            .RequireRateLimiting(SearchRateLimiting.AutocompletePolicy)
            .Produces<IReadOnlyList<LocationSuggestionResponse>>(StatusCodes.Status200OK)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status429TooManyRequests)
            .ProducesApiProblem(StatusCodes.Status502BadGateway)
            .ProducesApiProblem(StatusCodes.Status503ServiceUnavailable)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);

        group.MapGet("{placeId}", GetLocationDetailsAsync)
            .WithName("GetLocationDetails")
            .WithSummary("Gets the coordinates of a suggested city or region.")
            .WithDescription("Resolves the place id of a suggestion into its coordinates and ends the search session. " +
                "Generate a new session token for the next search.")
            .RequireRateLimiting(SearchRateLimiting.DetailsPolicy)
            .Produces<LocationDetailsResponse>(StatusCodes.Status200OK)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status429TooManyRequests)
            .ProducesApiProblem(StatusCodes.Status502BadGateway)
            .ProducesApiProblem(StatusCodes.Status503ServiceUnavailable)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> AutocompleteLocationsAsync(
        [AsParameters] AutocompleteLocationsRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        // Missing parameters become empty strings so the query validator reports them as required.
        var query = new AutocompleteLocationsQuery(
            request.Input ?? string.Empty,
            request.SessionToken ?? string.Empty,
            request.LanguageCode);

        var result = await sender.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        var response = result.Value
            .Select(suggestion => new LocationSuggestionResponse(
                suggestion.PlaceId,
                suggestion.Text,
                suggestion.MainText,
                suggestion.SecondaryText))
            .ToList();

        return Results.Ok(response);
    }

    private static async Task<IResult> GetLocationDetailsAsync(
        string placeId,
        [AsParameters] GetLocationDetailsRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var query = new GetLocationDetailsQuery(placeId, request.SessionToken ?? string.Empty, request.LanguageCode);

        var result = await sender.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        var place = result.Value;
        var response = new LocationDetailsResponse(
            place.PlaceId,
            place.FormattedAddress,
            place.Coordinates.Latitude,
            place.Coordinates.Longitude);

        return Results.Ok(response);
    }
}
