// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MapsterMapper;
using MediatR;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.Fixtures.Api.Extensions;
using Sporeo.Fixtures.Application.Venues.Queries.GetVenueDetails;
using Sporeo.Fixtures.Contracts.Venues.Responses;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Api.Endpoints.Venues;

public sealed class VenueEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/v1/venues")
            .WithTags("Venues");

        group.MapGet("{venueId:guid}", GetVenueDetailsAsync)
            .WithName("GetVenueDetails")
            .WithSummary("Gets detailed information for a single venue.")
            .WithDescription("Retrieves detailed venue data including optional address and coordinates.")
            .Produces<VenueDetailsResponse>(StatusCodes.Status200OK)
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> GetVenueDetailsAsync(
        Guid venueId,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var query = new GetVenueDetailsQuery(VenueId.FromValue(venueId));

        var result = await sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(mapper.Map<VenueDetailsResponse>(result.Value))
            : result.Error.ToProblemResult();
    }
}
