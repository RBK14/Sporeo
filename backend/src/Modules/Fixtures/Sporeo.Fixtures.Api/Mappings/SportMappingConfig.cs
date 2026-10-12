using Mapster;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Sports.Commands.CreateSport;
using Sporeo.Fixtures.Application.Sports.Commands.DeleteSport;
using Sporeo.Fixtures.Application.Sports.Commands.UpdateSport;
using Sporeo.Fixtures.Application.Sports.Queries.GetActiveSports;
using Sporeo.Fixtures.Application.Sports.Queries.GetAdminSportDetails;
using Sporeo.Fixtures.Application.Sports.Queries.GetAdminSports;
using Sporeo.Fixtures.Contracts.Sports.Requests;
using Sporeo.Fixtures.Contracts.Sports.Responses;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Api.Mappings;

internal sealed class SportMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        // Callers must run AdminRequestValidation first: typed ids throw on Guid.Empty.
        config.NewConfig<DeleteSportRequest, DeleteSportCommand>()
            .MapWith(src => new DeleteSportCommand(SportId.FromValue(src.SportId)));

        config.NewConfig<UpdateSportRequest, UpdateSportDto>()
            .MapToConstructor(true);

        config.NewConfig<CreateSportRequest, CreateSportCommand>()
            .MapToConstructor(true);

        config.NewConfig<ActiveSportReadModel, ActiveSportResponse>()
            .MapToConstructor(true);

        config.NewConfig<GetAdminSportsRequest, GetAdminSportsQuery>()
            .MapWith(src => new GetAdminSportsQuery(
                new PaginationParams(src.PageNumber, src.PageSize),
                new AdminSportFilters(
                    src.ExternalProviderName,
                    src.IncludeDeleted,
                    src.SearchTerm)));

        config.NewConfig<AdminSportListItemReadModel, AdminSportListItemResponse>()
            .MapToConstructor(true);

        config.NewConfig<AdminSportDetailsReadModel, AdminSportDetailsResponse>()
            .MapToConstructor(true);
    }
}
