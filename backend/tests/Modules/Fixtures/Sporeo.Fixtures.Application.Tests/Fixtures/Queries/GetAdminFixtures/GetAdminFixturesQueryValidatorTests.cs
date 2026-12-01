// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Common.ReadModels;
using Sporeo.Fixtures.Application.Fixtures.Queries.Common;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtures;
using Sporeo.Fixtures.Domain.Fixtures.Enums;

namespace Sporeo.Fixtures.Application.Tests.Fixtures.Queries.GetAdminFixtures;

public class GetAdminFixturesQueryValidatorTests
{
    private readonly GetAdminFixturesQueryValidator _validator = new();

    [Fact]
    public void Validate_WithDefaultFilters_ShouldSucceed()
    {
        var result = _validator.Validate(CreateQuery(new AdminFixtureFilters()));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithAllFilters_ShouldSucceed()
    {
        var filters = new AdminFixtureFilters(
            DateFrom: new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            DateTo: new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero),
            Statuses: [FixtureStatus.Scheduled, FixtureStatus.Postponed],
            ProviderKey: "thesportsdb",
            ProviderId: "123",
            IsManuallyEdited: true,
            IncludeDeleted: true,
            SearchTerm: "derby");

        var result = _validator.Validate(CreateQuery(filters));

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0, 10, "Pagination.InvalidPageNumber")]
    [InlineData(1, 0, "Pagination.InvalidPageSize")]
    [InlineData(1, 101, "Pagination.InvalidPageSize")]
    public void Validate_WithInvalidPagination_ShouldFail(int pageNumber, int pageSize, string expectedCode)
    {
        var query = new GetAdminFixturesQuery(new PaginationParams(pageNumber, pageSize), new AdminFixtureFilters());

        var result = _validator.Validate(query);

        result.Errors.Should().Contain(error => error.ErrorCode == expectedCode);
    }

    [Fact]
    public void Validate_WithNullFilters_ShouldFail()
    {
        var result = _validator.Validate(CreateQuery(null!));

        result.Errors.Should().ContainSingle(error => error.ErrorCode == "AdminFixtureFilters.Required");
    }

    [Fact]
    public void Validate_WithInvertedDateRange_ShouldFail()
    {
        var filters = new AdminFixtureFilters(
            DateFrom: new DateTimeOffset(2026, 2, 2, 0, 0, 0, TimeSpan.Zero),
            DateTo: new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero));

        var result = _validator.Validate(CreateQuery(filters));

        result.Errors.Should().Contain(error => error.ErrorCode == "AdminFixtureFilters.InvalidDateRange");
    }

    [Fact]
    public void Validate_WithUnknownStatus_ShouldFail()
    {
        var filters = new AdminFixtureFilters(Statuses: [(FixtureStatus)42]);

        var result = _validator.Validate(CreateQuery(filters));

        result.Errors.Should().Contain(error => error.ErrorCode == "AdminFixtureFilters.InvalidStatus");
    }

    [Fact]
    public void Validate_WithUnknownSyncState_ShouldFail()
    {
        var filters = new AdminFixtureFilters(SyncStates: [(SyncState)42]);

        var result = _validator.Validate(CreateQuery(filters));

        result.Errors.Should().Contain(error => error.ErrorCode == "AdminFixtureFilters.InvalidSyncState");
    }

    [Fact]
    public void Validate_WithProviderIdWithoutProviderKey_ShouldFail()
    {
        var filters = new AdminFixtureFilters(ProviderId: "123");

        var result = _validator.Validate(CreateQuery(filters));

        result.Errors.Should().Contain(error => error.ErrorCode == "AdminFixtureFilters.ProviderKeyRequired");
    }

    [Theory]
    [InlineData("sportsdb")]
    [InlineData("TheSportsDB")]
    public void Validate_WithUnknownProviderKey_ShouldFail(string providerKey)
    {
        var filters = new AdminFixtureFilters(ProviderKey: providerKey);

        var result = _validator.Validate(CreateQuery(filters));

        result.Errors.Should().Contain(error => error.ErrorCode == Errors.AdminFilters.UnknownProvider.Code);
    }

    [Fact]
    public void Validate_WithTooLongSearchTerm_ShouldFail()
    {
        var filters = new AdminFixtureFilters(SearchTerm: new string('a', 101));

        var result = _validator.Validate(CreateQuery(filters));

        result.Errors.Should().Contain(error => error.ErrorCode == "AdminFixtureFilters.SearchTermTooLong");
    }

    private static GetAdminFixturesQuery CreateQuery(AdminFixtureFilters filters) =>
        new(new PaginationParams(1, 20), filters);
}
