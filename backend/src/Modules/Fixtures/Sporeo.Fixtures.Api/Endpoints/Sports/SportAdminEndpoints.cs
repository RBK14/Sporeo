using MapsterMapper;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Sporeo.BuildingBlocks.Api.Authentication;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.Fixtures.Api.Extensions;
using Sporeo.Fixtures.Application.Sports.Commands.CreateSport;
using Sporeo.Fixtures.Application.Sports.Commands.DeleteSport;
using Sporeo.Fixtures.Application.Sports.Commands.UpdateSport;
using Sporeo.Fixtures.Application.Sports.Queries.GetAdminSportDetails;
using Sporeo.Fixtures.Application.Sports.Queries.GetAdminSports;
using Sporeo.Fixtures.Contracts.Common;
using Sporeo.Fixtures.Contracts.Sports.Requests;
using Sporeo.Fixtures.Contracts.Sports.Responses;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Api.Endpoints.Sports;

public sealed class SportAdminEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/v1/admin/sports")
            .WithTags("Sports")
            .RequireAuthorization(AuthorizationPolicies.Admin);

        group.MapGet("", GetAdminSportsAsync)
            .WithName("GetAdminSports")
            .WithSummary("Gets a paged list of sports for the administration panel.")
            .WithDescription("Retrieves a paginated list of sports with provider identity, league statistics, and audit metadata. " +
                "Supports filtering by provider, name search, and optionally includes soft-deleted sports.")
            .Produces<PagedResponse<AdminSportListItemResponse>>(StatusCodes.Status200OK)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);

        group.MapGet("{sportId:guid}", GetAdminSportDetailsAsync)
            .WithName("GetAdminSportDetails")
            .WithSummary("Gets the full administrative view of a sport.")
            .WithDescription("Retrieves sport details including provider identity, league statistics, and audit metadata. " +
                "Soft-deleted sports are included.")
            .Produces<AdminSportDetailsResponse>(StatusCodes.Status200OK)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);

        group.MapPost("", CreateSportAsync)
            .WithName("CreateSport")
            .WithSummary("Creates a new sport.")
            .WithDescription("Creates a sport aggregate with the specified display name.")
            .Produces<CreateSportResponse>(StatusCodes.Status201Created)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status400BadRequest)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);

        group.MapDelete("{sportId:guid}", DeleteSportAsync)
            .WithName("DeleteSport")
            .WithSummary("Soft-deletes a sport.")
            .WithDescription("Soft-deletes the sport together with all of its leagues, seasons and fixtures. " +
                "The operation is idempotent: deleting an already deleted sport returns 204 as well.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError)
            .ProducesApiProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapPut("{sportId:guid}", UpdateSportAsync)
            .WithName("UpdateSport")
            .WithSummary("Corrects the name of a sport.")
            .WithDescription("Replaces the display name of a sport. Deleted sports cannot be changed. " +
                "The operation is idempotent: repeating it with the same name returns 204 without further changes.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status409Conflict)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError)
            .ProducesApiProblem(StatusCodes.Status503ServiceUnavailable);
    }

    private static async Task<IResult> GetAdminSportsAsync(
        [AsParameters] GetAdminSportsRequest request,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var query = mapper.Map<GetAdminSportsQuery>(request);

        var result = await sender.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        var response = mapper.Map<PagedResponse<AdminSportListItemResponse>>(result.Value);

        return Results.Ok(response);
    }

    private static async Task<IResult> GetAdminSportDetailsAsync(
        Guid sportId,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();
        AdminRequestValidation.AddIfEmpty(sportId, "sportId", errors);

        if (errors.ToProblemResultOrNull() is { } validationProblem)
        {
            return validationProblem;
        }

        var query = new GetAdminSportDetailsQuery(SportId.FromValue(sportId));

        var result = await sender.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        var response = mapper.Map<AdminSportDetailsResponse>(result.Value);

        return Results.Ok(response);
    }

    private static async Task<IResult> CreateSportAsync(
        [FromBody] CreateSportRequest request,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var command = mapper.Map<CreateSportCommand>(request);

        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        var response = new CreateSportResponse(result.Value.Value);

        return Results.Created($"/api/v1/admin/sports/{result.Value.Value}", response);
    }

    private static async Task<IResult> DeleteSportAsync(
        [AsParameters] DeleteSportRequest request,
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

        var command = mapper.Map<DeleteSportCommand>(request);

        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        return Results.NoContent();
    }

    private static async Task<IResult> UpdateSportAsync(
        Guid sportId,
        [FromBody] UpdateSportRequest request,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();
        AdminRequestValidation.AddIfEmpty(sportId, "sportId", errors);

        if (errors.ToProblemResultOrNull() is { } validationProblem)
        {
            return validationProblem;
        }

        var command = new UpdateSportCommand(SportId.FromValue(sportId), mapper.Map<UpdateSportDto>(request));

        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        return Results.NoContent();
    }
}
