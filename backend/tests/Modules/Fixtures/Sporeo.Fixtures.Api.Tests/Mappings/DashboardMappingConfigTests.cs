// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Mapster;
using Sporeo.Fixtures.Application.Common.ReadModels;
using Sporeo.Fixtures.Application.Dashboard.Queries.GetAdminDashboard;
using Sporeo.Fixtures.Contracts.Dashboard.Requests;
using Sporeo.Fixtures.Contracts.Dashboard.Responses;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Api.Tests.Mappings;

public class DashboardMappingConfigTests
{
    private static readonly TypeAdapterConfig Config = CreateConfig();

    private static readonly DateTimeOffset Now = new(2026, 9, 1, 12, 0, 0, TimeSpan.Zero);

    private static TypeAdapterConfig CreateConfig()
    {
        var config = new TypeAdapterConfig();
        config.Scan(typeof(DependencyInjection).Assembly);
        return config;
    }

    [Theory]
    [InlineData(null, GetAdminDashboardQuery.DefaultRecentFixturesLimit)]
    [InlineData(12, 12)]
    [InlineData(0, 0)]
    public void GetAdminDashboardRequest_ShouldMapToQueryWithDefaultLimit(int? requested, int expected)
    {
        var query = new GetAdminDashboardRequest(requested).Adapt<GetAdminDashboardQuery>(Config);

        query.RecentFixturesLimit.Should().Be(expected);
    }

}
