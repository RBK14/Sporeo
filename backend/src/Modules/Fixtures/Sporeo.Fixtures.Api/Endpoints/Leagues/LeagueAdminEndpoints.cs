using MapsterMapper;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Api.Extensions;
using Sporeo.Fixtures.Application.Leagues.Commands.CreateLeague;
using Sporeo.Fixtures.Application.Leagues.Commands.DeleteLeague;
using Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagueDetails;
using Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagues;
using Sporeo.Fixtures.Contracts.Common;
using Sporeo.Fixtures.Contracts.Leagues.Requests;
using Sporeo.Fixtures.Contracts.Leagues.Responses;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;

namespace Sporeo.Fixtures.Api.Endpoints.Leagues;

public sealed class LeagueAdminEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/v1/admin/leagues")
            .WithTags("Leagues");
        // todo: RequireAuthorization() when authentication is wired up for admin routes.

        group.MapGet("", GetAdminLeaguesAsync)
            .WithName("GetAdminLeagues")
            .WithSummary("Gets a paged list of leagues for the administration panel.")
            .WithDescription("Retrieves a paginated list of leagues with monitoring and synchronization flags, current season, " +
                "and audit metadata. Supports filtering by sport, monitoring flag, manual-edit flag, provider, name search, " +
                "and optionally includes soft-deleted leagues.")
            .Produces<PagedResponse<AdminLeagueListItemResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        group.MapGet("{leagueId:guid}", GetAdminLeagueDetailsAsync)
            .WithName("GetAdminLeagueDetails")
            .WithSummary("Gets the full administrative view of a league.")
            .WithDescription("Retrieves league details including provider identity, synchronization state, audit metadata, " +
                "and all assigned seasons. Soft-deleted leagues and seasons are included.")
            .Produces<AdminLeagueDetailsResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        group.MapPost("", CreateLeagueAsync)
            .WithName("CreateLeague")
            .WithSummary("Creates a new league.")
            .WithDescription("Creates a league aggregate under the specified sport with an optional country association.")
            .Produces<CreateLeagueResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        group.MapDelete("{leagueId:guid}", DeleteLeagueAsync)
            .WithName("DeleteLeague")
            .WithSummary("Soft-deletes a league.")
            .WithDescription("Soft-deletes the league together with all of its seasons and fixtures and stops its monitoring. " +
                "The operation is idempotent: deleting an already deleted league returns 204 as well.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
    }

    private static async Task<IResult> GetAdminLeaguesAsync(
        [AsParameters] GetAdminLeaguesRequest request,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();
        AdminRequestValidation.AddIfEmpty(request.SportId, "sportId", errors);

        if (errors.ToProblemResultOrNull() is { } validationProblem)
        {
            return validationProblem;
        }

        var query = mapper.Map<GetAdminLeaguesQuery>(request);

        var result = await sender.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        var response = mapper.Map<PagedResponse<AdminLeagueListItemResponse>>(result.Value);

        return Results.Ok(response);
    }

    private static async Task<IResult> GetAdminLeagueDetailsAsync(
        Guid leagueId,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();
        AdminRequestValidation.AddIfEmpty(leagueId, "leagueId", errors);

        if (errors.ToProblemResultOrNull() is { } validationProblem)
        {
            return validationProblem;
        }

        var query = new GetAdminLeagueDetailsQuery(LeagueId.FromValue(leagueId));

        var result = await sender.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        var response = mapper.Map<AdminLeagueDetailsResponse>(result.Value);

        return Results.Ok(response);
    }

    private static async Task<IResult> CreateLeagueAsync(
        [FromBody] CreateLeagueRequest request,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var command = mapper.Map<CreateLeagueCommand>(request);

        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        var response = new CreateLeagueResponse(result.Value.Value);

        return Results.Created($"/api/v1/admin/leagues/{result.Value.Value}", response);
    }

    private static async Task<IResult> DeleteLeagueAsync(
        [AsParameters] DeleteLeagueRequest request,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();
        AdminRequestValidation.AddIfEmpty(request.LeagueId, "leagueId", errors);

        if (errors.ToProblemResultOrNull() is { } validationProblem)
        {
            return validationProblem;
        }

        var command = mapper.Map<DeleteLeagueCommand>(request);

        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        return Results.NoContent();
    }
}
