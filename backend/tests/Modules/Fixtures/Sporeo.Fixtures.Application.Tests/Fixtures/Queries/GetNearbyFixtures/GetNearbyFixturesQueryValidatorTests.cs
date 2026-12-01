// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Fixtures.Queries.Common;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetNearbyFixtures;

namespace Sporeo.Fixtures.Application.Tests.Fixtures.Queries.GetNearbyFixtures;

public sealed class GetNearbyFixturesQueryValidatorTests
{
    [Fact]
    public async Task Validate_WithValidQuery_ShouldSucceed()
    {
        var query = new GetNearbyFixturesQuery(52.2297, 21.0122, 1000, new FixtureFilters());

        var result = await new GetNearbyFixturesQueryValidator().ValidateAsync(query);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validate_WithZeroRadius_ShouldReturnInvalidRadiusCode()
    {
        var query = new GetNearbyFixturesQuery(52.2297, 21.0122, 0, new FixtureFilters());

        var result = await new GetNearbyFixturesQueryValidator().ValidateAsync(query);

        result.Errors.Should().ContainSingle(e => e.ErrorCode == Errors.NearbyFixtures.InvalidRadius.Code);
    }
}
