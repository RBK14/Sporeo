using Mapster;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Leagues.Commands.CreateLeague;
using Sporeo.Fixtures.Application.Leagues.Commands.DeleteLeague;
using Sporeo.Fixtures.Application.Leagues.Commands.UpdateLeagueMetadata;
using Sporeo.Fixtures.Application.Leagues.Queries.GetActiveLeagues;
using Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagueDetails;
using Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagues;
using Sporeo.Fixtures.Contracts.Leagues.Requests;
using Sporeo.Fixtures.Contracts.Leagues.Responses;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Api.Mappings;

internal sealed class LeagueMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        // Callers must run AdminRequestValidation first: typed ids throw on Guid.Empty.
        config.NewConfig<DeleteLeagueRequest, DeleteLeagueCommand>()
            .MapWith(src => new DeleteLeagueCommand(LeagueId.FromValue(src.LeagueId)));

        config.NewConfig<UpdateLeagueMetadataRequest, UpdateLeagueMetadataDto>()
            .MapToConstructor(true);

        config.NewConfig<CreateLeagueRequest, CreateLeagueCommand>()
            .MapWith(src => new CreateLeagueCommand(
                SportId.FromValue(src.SportId),
                src.Name,
                src.Country));

        config.NewConfig<ActiveLeagueReadModel, ActiveLeagueResponse>()
            .MapWith(src => new ActiveLeagueResponse(
                src.Id.Value,
                src.Name,
                src.Country,
                new ActiveLeagueSportResponse(src.SportId.Value, src.SportName),
                src.CurrentSeasonId == null
                    ? null
                    : new ActiveLeagueSeasonResponse(src.CurrentSeasonId.Value, src.CurrentSeasonName!)));

        // Callers must run AdminRequestValidation first: typed ids throw on Guid.Empty.
        config.NewConfig<GetAdminLeaguesRequest, GetAdminLeaguesQuery>()
            .MapWith(src => new GetAdminLeaguesQuery(
                new PaginationParams(src.PageNumber, src.PageSize),
                new AdminLeagueFilters(
                    src.SportId.HasValue ? SportId.FromValue(src.SportId.Value) : null,
                    src.IsMonitored,
                    src.IsManuallyEdited,
                    src.ExternalProviderName,
                    src.IncludeDeleted,
                    src.SearchTerm)));

        config.NewConfig<AdminLeagueListItemReadModel, AdminLeagueListItemResponse>()
            .Map(dest => dest.SyncState, src => src.SyncState.ToString())
            .MapToConstructor(true);

        config.NewConfig<AdminLeagueSportReadModel, AdminLeagueSportResponse>()
            .MapToConstructor(true);

        config.NewConfig<AdminLeagueSeasonReadModel, AdminLeagueSeasonResponse>()
            .MapToConstructor(true);

        config.NewConfig<AdminLeagueDetailsReadModel, AdminLeagueDetailsResponse>()
            .Map(dest => dest.SyncState, src => src.SyncState.ToString())
            .MapToConstructor(true);
    }
}
