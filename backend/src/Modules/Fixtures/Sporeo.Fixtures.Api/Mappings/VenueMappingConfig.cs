using Mapster;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Api.Extensions;
using Sporeo.Fixtures.Application.Venues.Commands.CreateVenue;
using Sporeo.Fixtures.Application.Venues.Commands.DeleteVenue;
using Sporeo.Fixtures.Application.Venues.Commands.RetryVenueGeocoding;
using Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueCoordinates;
using Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueMetadata;
using Sporeo.Fixtures.Application.Venues.Queries.GetAdminVenueDetails;
using Sporeo.Fixtures.Application.Venues.Queries.GetAdminVenues;
using Sporeo.Fixtures.Application.Venues.Queries.GetVenueDetails;
using Sporeo.Fixtures.Contracts.Venues.Requests;
using Sporeo.Fixtures.Contracts.Venues.Responses;
using Sporeo.Fixtures.Domain.Venues.Enums;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Api.Mappings;

internal sealed class VenueMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        // Callers must run AdminRequestValidation first: typed ids throw on Guid.Empty.
        config.NewConfig<DeleteVenueRequest, DeleteVenueCommand>()
            .MapWith(src => new DeleteVenueCommand(VenueId.FromValue(src.VenueId)));

        config.NewConfig<CreateVenueRequest, CreateVenueCommand>()
            .MapToConstructor(true);

        config.NewConfig<UpdateVenueMetadataRequest, UpdateVenueMetadataDto>()
            .MapToConstructor(true);

        // Callers must run AdminRequestValidation first: latitude and longitude are required.
        config.NewConfig<UpdateVenueCoordinatesRequest, UpdateVenueCoordinatesDto>()
            .MapWith(src => new UpdateVenueCoordinatesDto(
                src.Latitude!.Value,
                src.Longitude!.Value,
                src.Street,
                src.City,
                src.Country));

        // Callers must run AdminRequestValidation first: typed ids throw on Guid.Empty.
        config.NewConfig<RetryVenueGeocodingRequest, RetryVenueGeocodingCommand>()
            .MapWith(src => new RetryVenueGeocodingCommand(src.VenueIds.Select(VenueId.FromValue).ToList()));

        config.NewConfig<RetryVenueGeocodingResultDto, RetryVenueGeocodingResponse>()
            .MapToConstructor(true);

        config.NewConfig<VenueDetailsReadModel, VenueDetailsResponse>()
            .MapToConstructor(true);

        // Callers must run AdminRequestValidation first: enum parsing throws on unknown names.
        config.NewConfig<GetAdminVenuesRequest, GetAdminVenuesQuery>()
            .MapWith(src => new GetAdminVenuesQuery(
                new PaginationParams(src.PageNumber, src.PageSize),
                new AdminVenueFilters(
                    src.HasCoordinates,
                    AdminRequestValidation.ParseEnums<GeocodingStatus>(src.GeocodingStatuses),
                    src.IsManuallyEdited,
                    src.Country,
                    src.City,
                    src.IncludeDeleted,
                    src.SearchTerm)));

        config.NewConfig<AdminVenueListItemReadModel, AdminVenueListItemResponse>()
            .Map(dest => dest.GeocodingStatus, src => src.GeocodingStatus.ToString())
            .Map(dest => dest.SyncState, src => src.SyncState.ToString())
            .MapToConstructor(true);

        config.NewConfig<AdminVenueAddressReadModel, AdminVenueAddressResponse>()
            .MapToConstructor(true);

        config.NewConfig<AdminVenueCoordinatesReadModel, AdminVenueCoordinatesResponse>()
            .MapToConstructor(true);

        config.NewConfig<AdminVenueGeocodingReadModel, AdminVenueGeocodingResponse>()
            .Map(dest => dest.Status, src => src.Status.ToString())
            .MapToConstructor(true);

        config.NewConfig<AdminVenueDetailsReadModel, AdminVenueDetailsResponse>()
            .Map(dest => dest.SyncState, src => src.SyncState.ToString())
            .MapToConstructor(true);
    }
}
