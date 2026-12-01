// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Mapster;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Sports.Queries.GetActiveSports;
using Sporeo.Fixtures.Application.Sports.Queries.GetAdminSportDetails;
using Sporeo.Fixtures.Application.Sports.Queries.GetAdminSports;
using Sporeo.Fixtures.Contracts.Sports.Requests;
using Sporeo.Fixtures.Contracts.Sports.Responses;

namespace Sporeo.Fixtures.Api.Mappings;

internal sealed class SportMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<ActiveSportReadModel, ActiveSportResponse>()
            .MapToConstructor(true);

        config.NewConfig<GetAdminSportsRequest, GetAdminSportsQuery>()
            .MapWith(src => new GetAdminSportsQuery(
                new PaginationParams(src.PageNumber, src.PageSize),
                new AdminSportFilters(
                    src.ProviderKey,
                    src.IncludeDeleted,
                    src.SearchTerm)));

        config.NewConfig<AdminSportListItemReadModel, AdminSportListItemResponse>()
            .MapToConstructor(true);

        config.NewConfig<AdminSportDetailsReadModel, AdminSportDetailsResponse>()
            .MapToConstructor(true);
    }
}
