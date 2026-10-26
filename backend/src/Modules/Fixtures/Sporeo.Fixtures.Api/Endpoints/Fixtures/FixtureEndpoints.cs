using MapsterMapper;
using MediatR;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.Fixtures.Api.Extensions;
using Sporeo.Fixtures.Application.Fixtures.Queries.Common;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetFixtureDetails;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetNearbyFixtures;
using Sporeo.Fixtures.Contracts.Fixtures.Requests;
using Sporeo.Fixtures.Contracts.Fixtures.Responses;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Api.Endpoints.Fixtures;

public sealed class FixtureEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/v1/fixtures")
            .WithTags("Fixtures");

        group.MapGet("nearby", GetNearbyFixturesAsync)
            .WithName("GetNearbyFixtures")
            .WithSummary("Gets fixtures near a geographic point.")
            .WithDescription($"Retrieves up to {GetNearbyFixturesQuery.MaxResults} soonest fixtures within the specified radius " +
                "of a geographic origin, ordered by distance and optionally filtered by sport, league, date and status.")
            .Produces<IReadOnlyList<NearbyFixtureListItemResponse>>(StatusCodes.Status200OK)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);

        group.MapGet("{fixtureId:guid}", GetFixtureDetailsAsync)
            .WithName("GetFixtureDetails")
            .WithSummary("Gets detailed information for a single fixture.")
            .WithDescription("Retrieves detailed fixture data including optional venue, league, and season relations.")
            .Produces<FixtureDetailsResponse>(StatusCodes.Status200OK)
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> GetNearbyFixturesAsync(
        [AsParameters] GetNearbyFixturesRequest request,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();
        AdminRequestValidation.AddIfInvalidEnum<FixtureStatus>(
            request.Statuses, "statuses", AppErrors.AdminFilters.InvalidFixtureStatus, errors);

        if (errors.ToProblemResultOrNull() is { } validationProblem)
        {
            return validationProblem;
        }

        var filters = new FixtureFilters(
            request.SportId.HasValue ? SportId.FromValue(request.SportId.Value) : null,
            request.LeagueId.HasValue ? LeagueId.FromValue(request.LeagueId.Value) : null,
            request.DateFrom,
            request.DateTo,
            AdminRequestValidation.ParseEnums<FixtureStatus>(request.Statuses));
        var query = new GetNearbyFixturesQuery(
            request.Latitude,
            request.Longitude,
            request.RadiusInMeters,
            filters);

        var result = await sender.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        var response = mapper.Map<IReadOnlyList<NearbyFixtureListItemResponse>>(result.Value);

        return Results.Ok(response);
    }

    private static async Task<IResult> GetFixtureDetailsAsync(
        Guid fixtureId,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var query = new GetFixtureDetailsQuery(FixtureId.FromValue(fixtureId));

        var result = await sender.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        var response = mapper.Map<FixtureDetailsResponse>(result.Value);

        return Results.Ok(response);
    }
}
