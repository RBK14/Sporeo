// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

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
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;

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
        CancellationToken cancellationToken)
    {
        if (AdminRequestValidation.EmptyIdProblem(request.LeagueId, "leagueId") is { } validationProblem)
        {
            return validationProblem;
        }

        var command = new CreateSeasonCommand(
            LeagueId.FromValue(request.LeagueId),
            request.Name);

        var result = await sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? Results.Created($"/api/v1/admin/seasons/{result.Value.Value}", new CreateSeasonResponse(result.Value.Value))
            : result.Error.ToProblemResult();
    }

    private static async Task<IResult> DeleteSeasonAsync(
        [AsParameters] DeleteSeasonRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        if (AdminRequestValidation.EmptyIdProblem(request.SeasonId, "seasonId") is { } validationProblem)
        {
            return validationProblem;
        }

        var command = new DeleteSeasonCommand(SeasonId.FromValue(request.SeasonId));

        var result = await sender.Send(command, cancellationToken);

        return result.IsSuccess ? Results.NoContent() : result.Error.ToProblemResult();
    }

    private static async Task<IResult> SetCurrentSeasonAsync(
        [AsParameters] SetCurrentSeasonRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        if (AdminRequestValidation.EmptyIdProblem(request.SeasonId, "seasonId") is { } validationProblem)
        {
            return validationProblem;
        }

        var command = new SetCurrentSeasonCommand(SeasonId.FromValue(request.SeasonId));

        var result = await sender.Send(command, cancellationToken);

        return result.IsSuccess ? Results.NoContent() : result.Error.ToProblemResult();
    }
}
