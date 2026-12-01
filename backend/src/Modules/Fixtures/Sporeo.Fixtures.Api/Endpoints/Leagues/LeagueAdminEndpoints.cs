// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MapsterMapper;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Sporeo.BuildingBlocks.Api.Authentication;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.Fixtures.Api.Extensions;
using Sporeo.Fixtures.Application.Leagues.Commands.CreateLeague;
using Sporeo.Fixtures.Application.Leagues.Commands.DeleteLeague;
using Sporeo.Fixtures.Application.Leagues.Commands.SetLeagueMonitoring;
using Sporeo.Fixtures.Application.Leagues.Commands.UnlockLeagueForSync;
using Sporeo.Fixtures.Application.Leagues.Commands.UpdateLeagueMetadata;
using Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagueDetails;
using Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagues;
using Sporeo.Fixtures.Contracts.Common;
using Sporeo.Fixtures.Contracts.Leagues.Requests;
using Sporeo.Fixtures.Contracts.Leagues.Responses;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Api.Endpoints.Leagues;

public sealed class LeagueAdminEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/v1/admin/leagues")
            .WithTags("Leagues")
            .RequireAuthorization(AuthorizationPolicies.Admin);

        group.MapGet("", GetAdminLeaguesAsync)
            .WithName("GetAdminLeagues")
            .WithSummary("Gets a paged list of leagues for the administration panel.")
            .WithDescription("Retrieves a paginated list of leagues with monitoring and synchronization flags, current season, " +
                "and audit metadata. Supports filtering by sport, monitoring flag, manual-edit flag, provider, name search, " +
                "and optionally includes soft-deleted leagues.")
            .Produces<PagedResponse<AdminLeagueListItemResponse>>(StatusCodes.Status200OK)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);

        group.MapGet("{leagueId:guid}", GetAdminLeagueDetailsAsync)
            .WithName("GetAdminLeagueDetails")
            .WithSummary("Gets the full administrative view of a league.")
            .WithDescription("Retrieves league details including provider identity, synchronization state, audit metadata, " +
                "and all assigned seasons. Soft-deleted leagues and seasons are included.")
            .Produces<AdminLeagueDetailsResponse>(StatusCodes.Status200OK)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);

        group.MapPost("", CreateLeagueAsync)
            .WithName("CreateLeague")
            .WithSummary("Creates a new league.")
            .WithDescription("Creates a league aggregate under the specified sport with an optional country association.")
            .Produces<CreateLeagueResponse>(StatusCodes.Status201Created)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status400BadRequest)
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);

        group.MapDelete("{leagueId:guid}", DeleteLeagueAsync)
            .WithName("DeleteLeague")
            .WithSummary("Soft-deletes a league.")
            .WithDescription("Soft-deletes the league together with all of its seasons and fixtures and stops its monitoring. " +
                "The operation is idempotent: deleting an already deleted league returns 204 as well.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError)
            .ProducesApiProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapPut("{leagueId:guid}", UpdateLeagueMetadataAsync)
            .WithName("UpdateLeagueMetadata")
            .WithSummary("Manually corrects a league.")
            .WithDescription("Replaces the name and country of a league and locks it from external synchronization. " +
                "The sport of the league does not change. Deleted leagues cannot be changed. " +
                "The operation is idempotent: repeating it with the same data returns 204 without further changes.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status409Conflict)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError)
            .ProducesApiProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapPost("{leagueId:guid}/monitoring/enable", EnableLeagueMonitoringAsync)
            .WithName("EnableLeagueMonitoring")
            .WithSummary("Starts synchronizing fixtures of a league.")
            .WithDescription("Marks a league linked to an external provider as monitored and queues its initial fixture synchronization. " +
                "Leagues created manually or deleted cannot be monitored. " +
                "The operation is idempotent: enabling a monitored league returns 204 without queuing another synchronization.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status409Conflict)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError)
            .ProducesApiProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapPost("{leagueId:guid}/monitoring/disable", DisableLeagueMonitoringAsync)
            .WithName("DisableLeagueMonitoring")
            .WithSummary("Stops synchronizing fixtures of a league.")
            .WithDescription("Marks the league as not monitored, so background synchronization skips it. Existing fixtures are kept. " +
                "The operation is idempotent: disabling an unmonitored league returns 204 as well.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status409Conflict)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError)
            .ProducesApiProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapPost("{leagueId:guid}/unlock-sync", UnlockLeagueForSyncAsync)
            .WithName("UnlockLeagueForSync")
            .WithSummary("Returns a manually edited league to synchronization.")
            .WithDescription("Clears the manual-edit flag, so provider data may be applied to the league again. " +
                "Leagues created manually or deleted cannot be unlocked. " +
                "The operation is idempotent: unlocking a league that is not locked returns 204 as well.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status409Conflict)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError)
            .ProducesApiProblem(StatusCodes.Status503ServiceUnavailable);
    }

    private static async Task<IResult> GetAdminLeaguesAsync(
        [AsParameters] GetAdminLeaguesRequest request,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        if (AdminRequestValidation.EmptyIdProblem(request.SportId, "sportId") is { } validationProblem)
        {
            return validationProblem;
        }

        var query = mapper.Map<GetAdminLeaguesQuery>(request);

        var result = await sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(mapper.Map<PagedResponse<AdminLeagueListItemResponse>>(result.Value))
            : result.Error.ToProblemResult();
    }

    private static async Task<IResult> GetAdminLeagueDetailsAsync(
        Guid leagueId,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        if (AdminRequestValidation.EmptyIdProblem(leagueId, "leagueId") is { } validationProblem)
        {
            return validationProblem;
        }

        var query = new GetAdminLeagueDetailsQuery(LeagueId.FromValue(leagueId));

        var result = await sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(mapper.Map<AdminLeagueDetailsResponse>(result.Value))
            : result.Error.ToProblemResult();
    }

    private static async Task<IResult> CreateLeagueAsync(
        [FromBody] CreateLeagueRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        if (AdminRequestValidation.EmptyIdProblem(request.SportId, "sportId") is { } validationProblem)
        {
            return validationProblem;
        }

        var command = new CreateLeagueCommand(SportId.FromValue(request.SportId), request.Name, request.Country);

        var result = await sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? Results.Created($"/api/v1/admin/leagues/{result.Value.Value}", new CreateLeagueResponse(result.Value.Value))
            : result.Error.ToProblemResult();
    }

    private static async Task<IResult> DeleteLeagueAsync(
        [AsParameters] DeleteLeagueRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        if (AdminRequestValidation.EmptyIdProblem(request.LeagueId, "leagueId") is { } validationProblem)
        {
            return validationProblem;
        }

        var command = new DeleteLeagueCommand(LeagueId.FromValue(request.LeagueId));

        var result = await sender.Send(command, cancellationToken);

        return result.IsSuccess ? Results.NoContent() : result.Error.ToProblemResult();
    }

    private static async Task<IResult> UpdateLeagueMetadataAsync(
        Guid leagueId,
        [FromBody] UpdateLeagueMetadataRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        if (AdminRequestValidation.EmptyIdProblem(leagueId, "leagueId") is { } validationProblem)
        {
            return validationProblem;
        }

        var command = new UpdateLeagueMetadataCommand(
            LeagueId.FromValue(leagueId),
            request.Name,
            request.Country);

        var result = await sender.Send(command, cancellationToken);

        return result.IsSuccess ? Results.NoContent() : result.Error.ToProblemResult();
    }

    private static Task<IResult> EnableLeagueMonitoringAsync(
        Guid leagueId,
        ISender sender,
        CancellationToken cancellationToken) =>
        SendLeagueCommandAsync(leagueId, id => new SetLeagueMonitoringCommand(id, true), sender, cancellationToken);

    private static Task<IResult> DisableLeagueMonitoringAsync(
        Guid leagueId,
        ISender sender,
        CancellationToken cancellationToken) =>
        SendLeagueCommandAsync(leagueId, id => new SetLeagueMonitoringCommand(id, false), sender, cancellationToken);

    private static Task<IResult> UnlockLeagueForSyncAsync(
        Guid leagueId,
        ISender sender,
        CancellationToken cancellationToken) =>
        SendLeagueCommandAsync(leagueId, id => new UnlockLeagueForSyncCommand(id), sender, cancellationToken);

    private static async Task<IResult> SendLeagueCommandAsync(
        Guid leagueId,
        Func<LeagueId, ICommand> createCommand,
        ISender sender,
        CancellationToken cancellationToken)
    {
        if (AdminRequestValidation.EmptyIdProblem(leagueId, "leagueId") is { } validationProblem)
        {
            return validationProblem;
        }

        var result = await sender.Send(createCommand(LeagueId.FromValue(leagueId)), cancellationToken);

        return result.IsSuccess ? Results.NoContent() : result.Error.ToProblemResult();
    }
}
