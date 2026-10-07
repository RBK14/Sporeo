using MapsterMapper;
using MediatR;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Api.Extensions;
using Sporeo.Fixtures.Application.Venues.Commands.DeleteVenue;
using Sporeo.Fixtures.Application.Venues.Queries.GetAdminVenueDetails;
using Sporeo.Fixtures.Application.Venues.Queries.GetAdminVenues;
using Sporeo.Fixtures.Contracts.Common;
using Sporeo.Fixtures.Contracts.Venues.Requests;
using Sporeo.Fixtures.Contracts.Venues.Responses;
using Sporeo.Fixtures.Domain.Venues.Enums;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Api.Endpoints.Venues;

public sealed class VenueAdminEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/v1/admin/venues")
            .WithTags("Venues");
        // todo: RequireAuthorization() when authentication is wired up for admin routes.

        group.MapGet("", GetAdminVenuesAsync)
            .WithName("GetAdminVenues")
            .WithSummary("Gets a paged list of venues for the administration panel.")
            .WithDescription("Retrieves a paginated list of venues with location quality, geocoding outcome, and audit metadata. " +
                "Supports filtering by coordinates presence, geocoding statuses, manual-edit flag, country, city, " +
                "name search, and optionally includes soft-deleted venues.")
            .Produces<PagedResponse<AdminVenueListItemResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        group.MapGet("{venueId:guid}", GetAdminVenueDetailsAsync)
            .WithName("GetAdminVenueDetails")
            .WithSummary("Gets the full administrative view of a venue.")
            .WithDescription("Retrieves venue details used to verify address and geocoding data, including synchronization state, " +
                "fixture statistics, and audit metadata. Soft-deleted venues are included.")
            .Produces<AdminVenueDetailsResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        group.MapDelete("{venueId:guid}", DeleteVenueAsync)
            .WithName("DeleteVenue")
            .WithSummary("Soft-deletes a venue.")
            .WithDescription("Soft-deletes the venue and removes it from fixtures that have not taken place yet. Past fixtures keep the venue. " +
                "The operation is idempotent: deleting an already deleted venue returns 204 as well.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
    }

    private static async Task<IResult> GetAdminVenuesAsync(
        [AsParameters] GetAdminVenuesRequest request,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();
        AdminRequestValidation.AddIfInvalidEnum<GeocodingStatus>(
            request.GeocodingStatuses, "geocodingStatuses", AppErrors.AdminFilters.InvalidGeocodingStatus, errors);

        if (errors.ToProblemResultOrNull() is { } validationProblem)
        {
            return validationProblem;
        }

        var query = mapper.Map<GetAdminVenuesQuery>(request);

        var result = await sender.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        var response = mapper.Map<PagedResponse<AdminVenueListItemResponse>>(result.Value);

        return Results.Ok(response);
    }

    private static async Task<IResult> GetAdminVenueDetailsAsync(
        Guid venueId,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();
        AdminRequestValidation.AddIfEmpty(venueId, "venueId", errors);

        if (errors.ToProblemResultOrNull() is { } validationProblem)
        {
            return validationProblem;
        }

        var query = new GetAdminVenueDetailsQuery(VenueId.FromValue(venueId));

        var result = await sender.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        var response = mapper.Map<AdminVenueDetailsResponse>(result.Value);

        return Results.Ok(response);
    }

    private static async Task<IResult> DeleteVenueAsync(
        [AsParameters] DeleteVenueRequest request,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();
        AdminRequestValidation.AddIfEmpty(request.VenueId, "venueId", errors);

        if (errors.ToProblemResultOrNull() is { } validationProblem)
        {
            return validationProblem;
        }

        var command = mapper.Map<DeleteVenueCommand>(request);

        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        return Results.NoContent();
    }
}
