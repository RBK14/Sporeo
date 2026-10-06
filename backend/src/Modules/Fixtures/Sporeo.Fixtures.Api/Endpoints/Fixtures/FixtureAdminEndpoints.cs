using MapsterMapper;
using MediatR;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Api.Extensions;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtureDetails;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtures;
using Sporeo.Fixtures.Contracts.Common;
using Sporeo.Fixtures.Contracts.Fixtures.Requests;
using Sporeo.Fixtures.Contracts.Fixtures.Responses;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Api.Endpoints.Fixtures;

public sealed class FixtureAdminEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/v1/admin/fixtures")
            .WithTags("Fixtures");
        // todo: RequireAuthorization() when authentication is wired up for admin routes.

        group.MapGet("", GetAdminFixturesAsync)
            .WithName("GetAdminFixtures")
            .WithSummary("Searches fixtures for the administration panel.")
            .WithDescription("Retrieves a paginated list of fixtures with provider linkage, synchronization state, and audit metadata. " +
                "Supports filtering by sport, league, season, venue, date range, statuses, provider identity, manual-edit flag, " +
                "name search, and optionally includes soft-deleted fixtures.")
            .Produces<PagedResponse<AdminFixtureListItemResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        group.MapGet("{fixtureId:guid}", GetAdminFixtureDetailsAsync)
            .WithName("GetAdminFixtureDetails")
            .WithSummary("Gets the full administrative view of a fixture.")
            .WithDescription("Retrieves fixture details including synchronization state, audit history, and sport, league, season, " +
                "and venue relations. Soft-deleted fixtures are included.")
            .Produces<AdminFixtureDetailsResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError);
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
}
