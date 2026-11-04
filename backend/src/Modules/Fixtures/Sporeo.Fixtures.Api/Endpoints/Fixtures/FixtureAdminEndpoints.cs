using MapsterMapper;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Sporeo.BuildingBlocks.Api.Authentication;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.Fixtures.Api.Extensions;
using Sporeo.Fixtures.Application.Common.ReadModels;
using Sporeo.Fixtures.Application.Fixtures.Commands.ChangeFixtureStatus;
using Sporeo.Fixtures.Application.Fixtures.Commands.CreateFixture;
using Sporeo.Fixtures.Application.Fixtures.Commands.DeleteFixture;
using Sporeo.Fixtures.Application.Fixtures.Commands.UnlockFixtureForSync;
using Sporeo.Fixtures.Application.Fixtures.Commands.UpdateFixtureMetadata;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtureDetails;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtures;
using Sporeo.Fixtures.Contracts.Common;
using Sporeo.Fixtures.Contracts.Fixtures.Requests;
using Sporeo.Fixtures.Contracts.Fixtures.Responses;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Api.Endpoints.Fixtures;

public sealed class FixtureAdminEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/v1/admin/fixtures")
            .WithTags("Fixtures")
            .RequireAuthorization(AuthorizationPolicies.Admin);

        group.MapGet("", GetAdminFixturesAsync)
            .WithName("GetAdminFixtures")
            .WithSummary("Searches fixtures for the administration panel.")
            .WithDescription("Retrieves a paginated list of fixtures with provider linkage, synchronization state, and audit metadata. " +
                "Supports filtering by sport, league, season, venue, date range, statuses, provider identity, manual-edit flag, " +
                "name search, and optionally includes soft-deleted fixtures.")
            .Produces<PagedResponse<AdminFixtureListItemResponse>>(StatusCodes.Status200OK)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);

        group.MapPost("", CreateFixtureAsync)
            .WithName("CreateFixture")
            .WithSummary("Creates a fixture manually.")
            .WithDescription("Creates a fixture without a provider under the specified sport and, optionally, league, season and venue. " +
                "The league must belong to the sport and the season to the league; a season requires its league. " +
                "Synchronization never changes the created fixture.")
            .Produces<CreateFixtureResponse>(StatusCodes.Status201Created)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status400BadRequest)
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status409Conflict)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError)
            .ProducesApiProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapGet("{fixtureId:guid}", GetAdminFixtureDetailsAsync)
            .WithName("GetAdminFixtureDetails")
            .WithSummary("Gets the full administrative view of a fixture.")
            .WithDescription("Retrieves fixture details including synchronization state, audit history, and sport, league, season, " +
                "and venue relations. Soft-deleted fixtures are included.")
            .Produces<AdminFixtureDetailsResponse>(StatusCodes.Status200OK)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);

        group.MapDelete("{fixtureId:guid}", DeleteFixtureAsync)
            .WithName("DeleteFixture")
            .WithSummary("Soft-deletes a fixture.")
            .WithDescription("Soft-deletes a single fixture. It stays in the database with its deletion date for auditing. " +
                "The operation is idempotent: deleting an already deleted fixture returns 204 as well.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);

        group.MapPut("{fixtureId:guid}", UpdateFixtureMetadataAsync)
            .WithName("UpdateFixtureMetadata")
            .WithSummary("Manually corrects a fixture.")
            .WithDescription("Replaces the name, start date and venue of a fixture and locks it from external synchronization, " +
                "so later provider data no longer overwrites it. A null venue removes the venue. Finished and deleted fixtures cannot be changed. " +
                "The operation is idempotent: repeating it with the same data returns 204 without further changes.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status409Conflict)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError)
            .ProducesApiProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapPut("{fixtureId:guid}/status", ChangeFixtureStatusAsync)
            .WithName("ChangeFixtureStatus")
            .WithSummary("Changes the status of a fixture regardless of provider data.")
            .WithDescription("Sets the fixture status and locks the fixture from external synchronization, " +
                "so the provider cannot overwrite it. Scheduled and postponed fixtures can move between each other " +
                "or become cancelled or finished; a cancelled fixture can be restored to scheduled or postponed. " +
                "Finished and deleted fixtures cannot be changed. " +
                "The operation is idempotent: requesting the current status returns 204 as well.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status409Conflict)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError)
            .ProducesApiProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapPost("{fixtureId:guid}/unlock-sync", UnlockFixtureForSyncAsync)
            .WithName("UnlockFixtureForSync")
            .WithSummary("Returns a manually edited fixture to synchronization.")
            .WithDescription("Clears the manual-edit flag, so the next synchronization applies provider data to the fixture again. " +
                "Fixtures created manually, cancelled, finished or deleted cannot be unlocked. " +
                "The operation is idempotent: unlocking a fixture that is not locked returns 204 as well.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status409Conflict)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError)
            .ProducesApiProblem(StatusCodes.Status503ServiceUnavailable);
    }

    private static async Task<IResult> GetAdminFixturesAsync(
        [AsParameters] GetAdminFixturesRequest request,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();
        AdminRequestValidation.AddIfEmpty(request.SportId, "sportId", errors);
        AdminRequestValidation.AddIfEmpty(request.LeagueId, "leagueId", errors);
        AdminRequestValidation.AddIfEmpty(request.SeasonId, "seasonId", errors);
        AdminRequestValidation.AddIfEmpty(request.VenueId, "venueId", errors);
        AdminRequestValidation.AddIfInvalidEnum<FixtureStatus>(
            request.Statuses, "statuses", AppErrors.AdminFilters.InvalidFixtureStatus, errors);
        AdminRequestValidation.AddIfInvalidEnum<SyncState>(
            request.SyncStates, "syncStates", AppErrors.AdminFilters.InvalidSyncState, errors);

        if (errors.ToProblemResultOrNull() is { } validationProblem)
        {
            return validationProblem;
        }

        var query = mapper.Map<GetAdminFixturesQuery>(request);

        var result = await sender.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        var response = mapper.Map<PagedResponse<AdminFixtureListItemResponse>>(result.Value);

        return Results.Ok(response);
    }

    private static async Task<IResult> GetAdminFixtureDetailsAsync(
        Guid fixtureId,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();
        AdminRequestValidation.AddIfEmpty(fixtureId, "fixtureId", errors);

        if (errors.ToProblemResultOrNull() is { } validationProblem)
        {
            return validationProblem;
        }

        var query = new GetAdminFixtureDetailsQuery(FixtureId.FromValue(fixtureId));

        var result = await sender.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        var response = mapper.Map<AdminFixtureDetailsResponse>(result.Value);

        return Results.Ok(response);
    }

    private static async Task<IResult> DeleteFixtureAsync(
        [AsParameters] DeleteFixtureRequest request,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();
        AdminRequestValidation.AddIfEmpty(request.FixtureId, "fixtureId", errors);

        if (errors.ToProblemResultOrNull() is { } validationProblem)
        {
            return validationProblem;
        }

        var command = mapper.Map<DeleteFixtureCommand>(request);

        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        return Results.NoContent();
    }

    private static async Task<IResult> CreateFixtureAsync(
        [FromBody] CreateFixtureRequest request,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();
        AdminRequestValidation.AddIfMissing(request.SportId, "sportId", errors);
        AdminRequestValidation.AddIfEmpty(request.SportId, "sportId", errors);
        AdminRequestValidation.AddIfEmpty(request.LeagueId, "leagueId", errors);
        AdminRequestValidation.AddIfEmpty(request.SeasonId, "seasonId", errors);
        AdminRequestValidation.AddIfMissing(request.StartDate, "startDate", errors);
        AdminRequestValidation.AddIfEmpty(request.VenueId, "venueId", errors);

        if (errors.ToProblemResultOrNull() is { } validationProblem)
        {
            return validationProblem;
        }

        var command = mapper.Map<CreateFixtureCommand>(request);

        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        var response = new CreateFixtureResponse(result.Value.Value);

        return Results.Created($"/api/v1/admin/fixtures/{result.Value.Value}", response);
    }

    private static async Task<IResult> UpdateFixtureMetadataAsync(
        Guid fixtureId,
        [FromBody] UpdateFixtureMetadataRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();
        AdminRequestValidation.AddIfEmpty(fixtureId, "fixtureId", errors);
        AdminRequestValidation.AddIfMissing(request.StartDate, "startDate", errors);
        AdminRequestValidation.AddIfEmpty(request.VenueId, "venueId", errors);

        if (errors.ToProblemResultOrNull() is { } validationProblem)
        {
            return validationProblem;
        }

        var command = new UpdateFixtureMetadataCommand(
            FixtureId.FromValue(fixtureId),
            request.Name,
            request.StartDate!.Value,
            request.VenueId.HasValue ? VenueId.FromValue(request.VenueId.Value) : null);

        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        return Results.NoContent();
    }

    private static async Task<IResult> ChangeFixtureStatusAsync(
        Guid fixtureId,
        [FromBody] ChangeFixtureStatusRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();
        AdminRequestValidation.AddIfEmpty(fixtureId, "fixtureId", errors);
        AdminRequestValidation.AddIfMissingOrInvalidEnum<FixtureStatus>(
            request.Status, "status", AppErrors.Fixture.InvalidStatus, errors);

        if (errors.ToProblemResultOrNull() is { } validationProblem)
        {
            return validationProblem;
        }

        AdminRequestValidation.TryParseEnum<FixtureStatus>(request.Status!.Trim(), out var status);
        var command = new ChangeFixtureStatusCommand(FixtureId.FromValue(fixtureId), status);

        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        return Results.NoContent();
    }

    private static async Task<IResult> UnlockFixtureForSyncAsync(
        Guid fixtureId,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();
        AdminRequestValidation.AddIfEmpty(fixtureId, "fixtureId", errors);

        if (errors.ToProblemResultOrNull() is { } validationProblem)
        {
            return validationProblem;
        }

        var result = await sender.Send(new UnlockFixtureForSyncCommand(FixtureId.FromValue(fixtureId)), cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        return Results.NoContent();
    }
}
