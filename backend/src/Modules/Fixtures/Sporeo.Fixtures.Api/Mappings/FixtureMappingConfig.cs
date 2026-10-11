using Mapster;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Api.Extensions;
using Sporeo.Fixtures.Application.Common.ReadModels;
using Sporeo.Fixtures.Application.Fixtures.Commands.CreateFixture;
using Sporeo.Fixtures.Application.Fixtures.Commands.DeleteFixture;
using Sporeo.Fixtures.Application.Fixtures.Commands.UpdateFixtureMetadata;
using Sporeo.Fixtures.Application.Fixtures.Queries.Common;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtureDetails;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtures;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetFixtureDetails;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetFixtures;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetNearbyFixtures;
using Sporeo.Fixtures.Contracts.Fixtures.Requests;
using Sporeo.Fixtures.Contracts.Fixtures.Responses;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Api.Mappings;

internal sealed class FixtureMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        // Callers must run AdminRequestValidation first: typed ids throw on Guid.Empty.
        config.NewConfig<DeleteFixtureRequest, DeleteFixtureCommand>()
            .MapWith(src => new DeleteFixtureCommand(FixtureId.FromValue(src.FixtureId)));

        // Callers must run AdminRequestValidation first: typed ids throw on Guid.Empty, the sport and start date are required.
        config.NewConfig<CreateFixtureRequest, CreateFixtureCommand>()
            .MapWith(src => new CreateFixtureCommand(
                SportId.FromValue(src.SportId!.Value),
                src.LeagueId.HasValue ? LeagueId.FromValue(src.LeagueId.Value) : null,
                src.SeasonId.HasValue ? SeasonId.FromValue(src.SeasonId.Value) : null,
                src.Name,
                src.StartDate!.Value,
                src.VenueId.HasValue ? VenueId.FromValue(src.VenueId.Value) : null));

        // Callers must run AdminRequestValidation first: typed ids throw on Guid.Empty and the start date is required.
        config.NewConfig<UpdateFixtureMetadataRequest, UpdateFixtureMetadataDto>()
            .MapWith(src => new UpdateFixtureMetadataDto(
                src.Name,
                src.StartDate!.Value,
                src.VenueId.HasValue ? VenueId.FromValue(src.VenueId.Value) : null));

        config.NewConfig<FixtureListItemReadModel, FixtureListItemResponse>()
            .MapToConstructor(true);

        config.NewConfig<NearbyFixtureListItemReadModel, NearbyFixtureListItemResponse>()
            .MapToConstructor(true);

        config.NewConfig<FixtureSportReadModel, FixtureSportResponse>()
            .MapToConstructor(true);

        config.NewConfig<FixtureLeagueReadModel, FixtureLeagueResponse>()
            .MapToConstructor(true);

        config.NewConfig<FixtureSeasonReadModel, FixtureSeasonResponse>()
            .MapToConstructor(true);

        config.NewConfig<FixtureVenueReadModel, FixtureVenueResponse>()
            .MapToConstructor(true);

        config.NewConfig<FixtureDetailsReadModel, FixtureDetailsResponse>()
            .Map(dest => dest.Status, src => src.Status.ToString())
            .MapToConstructor(true);

        // Callers must run AdminRequestValidation first: typed ids and enum parsing throw on invalid input.
        config.NewConfig<GetAdminFixturesRequest, GetAdminFixturesQuery>()
            .MapWith(src => ToQuery(src));

        config.NewConfig<AdminFixtureListItemReadModel, AdminFixtureListItemResponse>()
            .Map(dest => dest.Status, src => src.Status.ToString())
            .Map(dest => dest.SyncState, src => src.SyncState.ToString())
            .MapToConstructor(true);

        config.NewConfig<AdminFixtureSyncReadModel, AdminFixtureSyncResponse>()
            .Map(dest => dest.State, src => src.State.ToString())
            .MapToConstructor(true);

        config.NewConfig<AdminFixtureSportReadModel, AdminFixtureSportResponse>()
            .MapToConstructor(true);

        config.NewConfig<AdminFixtureLeagueReadModel, AdminFixtureLeagueResponse>()
            .MapToConstructor(true);

        config.NewConfig<AdminFixtureSeasonReadModel, AdminFixtureSeasonResponse>()
            .MapToConstructor(true);

        config.NewConfig<AdminFixtureVenueReadModel, AdminFixtureVenueResponse>()
            .Map(dest => dest.GeocodingStatus, src => src.GeocodingStatus.ToString())
            .MapToConstructor(true);

        config.NewConfig<AdminFixtureDetailsReadModel, AdminFixtureDetailsResponse>()
            .Map(dest => dest.Status, src => src.Status.ToString())
            .MapToConstructor(true);
    }

    private static GetAdminFixturesQuery ToQuery(GetAdminFixturesRequest request)
    {
        var filters = new AdminFixtureFilters(
            request.SportId.HasValue ? SportId.FromValue(request.SportId.Value) : null,
            request.LeagueId.HasValue ? LeagueId.FromValue(request.LeagueId.Value) : null,
            request.SeasonId.HasValue ? SeasonId.FromValue(request.SeasonId.Value) : null,
            request.VenueId.HasValue ? VenueId.FromValue(request.VenueId.Value) : null,
            request.DateFrom,
            request.DateTo,
            AdminRequestValidation.ParseEnums<FixtureStatus>(request.Statuses),
            request.ExternalProviderName,
            request.ExternalProviderId,
            request.IsManuallyEdited,
            request.IncludeDeleted,
            request.SearchTerm,
            AdminRequestValidation.ParseEnums<SyncState>(request.SyncStates));

        return new GetAdminFixturesQuery(new PaginationParams(request.PageNumber, request.PageSize), filters);
    }
}
