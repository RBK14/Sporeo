// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Mapster;
using Sporeo.Fixtures.Application.Dashboard.Queries.GetAdminDashboard;
using Sporeo.Fixtures.Contracts.Dashboard.Requests;
using Sporeo.Fixtures.Contracts.Dashboard.Responses;

namespace Sporeo.Fixtures.Api.Mappings;

internal sealed class DashboardMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<GetAdminDashboardRequest, GetAdminDashboardQuery>()
            .MapWith(src => new GetAdminDashboardQuery(
                src.RecentFixturesLimit ?? GetAdminDashboardQuery.DefaultRecentFixturesLimit));

        config.NewConfig<AdminDashboardCountersReadModel, AdminDashboardCountersResponse>()
            .MapToConstructor(true);

        config.NewConfig<AdminDashboardRecentFixtureReadModel, AdminDashboardRecentFixtureResponse>()
            .Map(dest => dest.Status, src => src.Status.ToString())
            .Map(dest => dest.SyncState, src => src.SyncState.ToString())
            .MapToConstructor(true);

        config.NewConfig<AdminDashboardSportFixturesReadModel, AdminDashboardSportFixturesResponse>()
            .MapToConstructor(true);

        config.NewConfig<AdminDashboardReadModel, AdminDashboardResponse>()
            .MapToConstructor(true);
    }
}
