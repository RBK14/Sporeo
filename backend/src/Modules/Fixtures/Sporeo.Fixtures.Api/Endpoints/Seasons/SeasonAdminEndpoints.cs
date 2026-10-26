using MapsterMapper;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Sporeo.BuildingBlocks.Api.Authentication;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.Fixtures.Api.Extensions;
using Sporeo.Fixtures.Application.Seasons.Commands.CreateSeason;
using Sporeo.Fixtures.Application.Seasons.Commands.DeleteSeason;
using Sporeo.Fixtures.Application.Seasons.Commands.SetCurrentSeason;
using Sporeo.Fixtures.Contracts.Seasons.Requests;
using Sporeo.Fixtures.Contracts.Seasons.Responses;

namespace Sporeo.Fixtures.Api.Endpoints.Seasons;

public sealed class SeasonAdminEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/v1/admin/seasons")
            .WithTags("Seasons")
            .RequireAuthorization(AuthorizationPolicies.Admin);

        group.MapPost("", CreateSeasonAsync)
            .WithName("CreateSeason")
            .WithSummary("Creates a new season.")
            .WithDescription("Creates a season aggregate under the specified league.")
            .Produces<CreateSeasonResponse>(StatusCodes.Status201Created)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status400BadRequest)
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);

        group.MapDelete("{seasonId:guid}", DeleteSeasonAsync)
            .WithName("DeleteSeason")
            .WithSummary("Soft-deletes a season.")
            .WithDescription("Soft-deletes the season together with all of its fixtures. " +
                "The operation is idempotent: deleting an already deleted season returns 204 as well.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError)
            .ProducesApiProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapPost("{seasonId:guid}/set-current", SetCurrentSeasonAsync)
            .WithName("SetCurrentSeason")
            .WithSummary("Makes a season the current season of its league.")
            .WithDescription("Marks the season as current and releases the previous current season of the same league. " +
                "Deleted seasons cannot be made current. A later synchronization of a provider league may move the " +
                "current season to the season of its next fixture again. " +
                "The operation is idempotent: making the current season current returns 204 as well.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status409Conflict)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError)
            .ProducesApiProblem(StatusCodes.Status503ServiceUnavailable);
    }

    private static async Task<IResult> CreateSeasonAsync(
        [FromBody] CreateSeasonRequest request,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var command = mapper.Map<CreateSeasonCommand>(request);

        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        var response = new CreateSeasonResponse(result.Value.Value);

        return Results.Created($"/api/v1/admin/seasons/{result.Value.Value}", response);
    }

    private static async Task<IResult> DeleteSeasonAsync(
        [AsParameters] DeleteSeasonRequest request,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();
        AdminRequestValidation.AddIfEmpty(request.SeasonId, "seasonId", errors);

        if (errors.ToProblemResultOrNull() is { } validationProblem)
        {
            return validationProblem;
        }

        var command = mapper.Map<DeleteSeasonCommand>(request);

        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        return Results.NoContent();
    }

    private static async Task<IResult> SetCurrentSeasonAsync(
        [AsParameters] SetCurrentSeasonRequest request,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();
        AdminRequestValidation.AddIfEmpty(request.SeasonId, "seasonId", errors);

        if (errors.ToProblemResultOrNull() is { } validationProblem)
        {
            return validationProblem;
        }

        var command = mapper.Map<SetCurrentSeasonCommand>(request);

        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        return Results.NoContent();
    }
}
