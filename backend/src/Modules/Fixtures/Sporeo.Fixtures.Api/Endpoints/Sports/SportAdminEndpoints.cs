using MapsterMapper;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Sporeo.Fixtures.Api.Extensions;
using Sporeo.Fixtures.Application.Sports.Commands.CreateSport;
using Sporeo.Fixtures.Application.Sports.Queries.GetAdminSports;
using Sporeo.Fixtures.Contracts.Common;
using Sporeo.Fixtures.Contracts.Sports.Requests;
using Sporeo.Fixtures.Contracts.Sports.Responses;

namespace Sporeo.Fixtures.Api.Endpoints.Sports;

public sealed class SportAdminEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/v1/admin/sports")
            .WithTags("Sports");
        // todo: RequireAuthorization() when authentication is wired up for admin routes.

        group.MapGet("", GetAdminSportsAsync)
            .WithName("GetAdminSports")
            .WithSummary("Gets a paged list of sports for the administration panel.")
            .WithDescription("Retrieves a paginated list of sports with provider identity, league statistics, and audit metadata. " +
                "Supports filtering by provider, name search, and optionally includes soft-deleted sports.")
            .Produces<PagedResponse<AdminSportListItemResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        group.MapPost("", CreateSportAsync)
            .WithName("CreateSport")
            .WithSummary("Creates a new sport.")
            .WithDescription("Creates a sport aggregate with the specified display name.")
            .Produces<CreateSportResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status500InternalServerError);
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
}
