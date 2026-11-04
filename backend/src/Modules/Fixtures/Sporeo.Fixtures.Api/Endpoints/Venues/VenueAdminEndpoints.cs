using MapsterMapper;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Sporeo.BuildingBlocks.Api.Authentication;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.Fixtures.Api.Extensions;
using Sporeo.Fixtures.Application.Venues.Commands.CreateVenue;
using Sporeo.Fixtures.Application.Venues.Commands.DeleteVenue;
using Sporeo.Fixtures.Application.Venues.Commands.RetryVenueGeocoding;
using Sporeo.Fixtures.Application.Venues.Commands.UnlockVenueForSync;
using Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueCoordinates;
using Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueMetadata;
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
            .WithTags("Venues")
            .RequireAuthorization(AuthorizationPolicies.Admin);

        group.MapGet("", GetAdminVenuesAsync)
            .WithName("GetAdminVenues")
            .WithSummary("Gets a paged list of venues for the administration panel.")
            .WithDescription("Retrieves a paginated list of venues with location quality, geocoding outcome, and audit metadata. " +
                "Supports filtering by coordinates presence, geocoding statuses, manual-edit flag, country, city, " +
                "name search, and optionally includes soft-deleted venues.")
            .Produces<PagedResponse<AdminVenueListItemResponse>>(StatusCodes.Status200OK)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);

        group.MapGet("{venueId:guid}", GetAdminVenueDetailsAsync)
            .WithName("GetAdminVenueDetails")
            .WithSummary("Gets the full administrative view of a venue.")
            .WithDescription("Retrieves venue details used to verify address and geocoding data, including synchronization state, " +
                "fixture statistics, and audit metadata. Soft-deleted venues are included.")
            .Produces<AdminVenueDetailsResponse>(StatusCodes.Status200OK)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);

        group.MapPost("", CreateVenueAsync)
            .WithName("CreateVenue")
            .WithSummary("Creates a venue manually.")
            .WithDescription("Creates a venue that is not linked to an external provider, so synchronization never changes it. " +
                "The address and coordinates are optional; a venue created without coordinates is geocoded in the background. " +
                "Coordinates are given as a pair and the country is required when a street or city is given.")
            .Produces<CreateVenueResponse>(StatusCodes.Status201Created)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);

        group.MapPut("{venueId:guid}", UpdateVenueMetadataAsync)
            .WithName("UpdateVenueMetadata")
            .WithSummary("Manually corrects a venue.")
            .WithDescription("Replaces the name of a venue and locks it from external synchronization. " +
                "The location is set with the location endpoint. Deleted venues cannot be changed. " +
                "The operation is idempotent: repeating it with the same data returns 204 without further changes.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status409Conflict)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError)
            .ProducesApiProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapDelete("{venueId:guid}", DeleteVenueAsync)
            .WithName("DeleteVenue")
            .WithSummary("Soft-deletes a venue.")
            .WithDescription("Soft-deletes the venue and removes it from fixtures that have not taken place yet. Past fixtures keep the venue. " +
                "The operation is idempotent: deleting an already deleted venue returns 204 as well.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError)
            .ProducesApiProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapPut("{venueId:guid}/location", UpdateVenueCoordinatesAsync)
            .WithName("UpdateVenueCoordinates")
            .WithSummary("Manually sets the location of a venue.")
            .WithDescription("Replaces the coordinates and address of a venue, for example when geocoding found no location, " +
                "and locks the venue from external synchronization. Omitting the country removes the address. " +
                "The operation is idempotent: repeating it with the same data returns 204 without further changes.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status409Conflict)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError)
            .ProducesApiProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapPost("geocoding/retry", RetryVenueGeocodingAsync)
            .WithName("RetryVenueGeocoding")
            .WithSummary("Queues venues for another geocoding attempt.")
            .WithDescription("Queues another geocoding attempt for up to 100 venues; the geocoding runs in the background. " +
                "Unknown, deleted and already geocoded venues are skipped, so the request can be safely repeated. " +
                "Returns how many venues were queued and skipped.")
            .Produces<RetryVenueGeocodingResponse>(StatusCodes.Status202Accepted)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status500InternalServerError)
            .ProducesApiProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapPost("{venueId:guid}/unlock-sync", UnlockVenueForSyncAsync)
            .WithName("UnlockVenueForSync")
            .WithSummary("Returns a manually edited venue to synchronization.")
            .WithDescription("Clears the manual-edit flag, so the next synchronization applies provider data to the venue again. " +
                "Venues created manually or deleted cannot be unlocked. " +
                "The operation is idempotent: unlocking a venue that is not locked returns 204 as well.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status409Conflict)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError)
            .ProducesApiProblem(StatusCodes.Status503ServiceUnavailable);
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

    private static async Task<IResult> CreateVenueAsync(
        [FromBody] CreateVenueRequest request,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var command = mapper.Map<CreateVenueCommand>(request);

        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        var response = new CreateVenueResponse(result.Value.Value);

        return Results.Created($"/api/v1/admin/venues/{result.Value.Value}", response);
    }

    private static async Task<IResult> UpdateVenueMetadataAsync(
        Guid venueId,
        [FromBody] UpdateVenueMetadataRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();
        AdminRequestValidation.AddIfEmpty(venueId, "venueId", errors);

        if (errors.ToProblemResultOrNull() is { } validationProblem)
        {
            return validationProblem;
        }

        var command = new UpdateVenueMetadataCommand(
            VenueId.FromValue(venueId),
            request.Name);

        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        return Results.NoContent();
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

    private static async Task<IResult> UpdateVenueCoordinatesAsync(
        Guid venueId,
        [FromBody] UpdateVenueCoordinatesRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();
        AdminRequestValidation.AddIfEmpty(venueId, "venueId", errors);
        AdminRequestValidation.AddIfMissing(request.Latitude, "latitude", errors);
        AdminRequestValidation.AddIfMissing(request.Longitude, "longitude", errors);

        if (errors.ToProblemResultOrNull() is { } validationProblem)
        {
            return validationProblem;
        }

        var command = new UpdateVenueCoordinatesCommand(
            VenueId.FromValue(venueId),
            request.Latitude!.Value,
            request.Longitude!.Value,
            request.Street,
            request.City,
            request.Country);

        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        return Results.NoContent();
    }

    private static async Task<IResult> RetryVenueGeocodingAsync(
        [FromBody] RetryVenueGeocodingRequest request,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();
        if (request.VenueIds is null || request.VenueIds.Count == 0)
        {
            errors.Add(AppErrors.Venue.GeocodingRetryEmpty);
        }
        else
        {
            foreach (var venueId in request.VenueIds)
            {
                AdminRequestValidation.AddIfEmpty(venueId, "venueIds", errors);
            }
        }

        if (errors.ToProblemResultOrNull() is { } validationProblem)
        {
            return validationProblem;
        }

        var command = mapper.Map<RetryVenueGeocodingCommand>(request);

        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        var response = mapper.Map<RetryVenueGeocodingResponse>(result.Value);

        return Results.Accepted(value: response);
    }

    private static async Task<IResult> UnlockVenueForSyncAsync(
        Guid venueId,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();
        AdminRequestValidation.AddIfEmpty(venueId, "venueId", errors);

        if (errors.ToProblemResultOrNull() is { } validationProblem)
        {
            return validationProblem;
        }

        var result = await sender.Send(new UnlockVenueForSyncCommand(VenueId.FromValue(venueId)), cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        return Results.NoContent();
    }
}
