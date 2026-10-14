using FluentAssertions;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Sports.Queries.GetAdminSports;

namespace Sporeo.Fixtures.Application.Tests.Sports.Queries.GetAdminSports;

public class GetAdminSportsQueryValidatorTests
{
    private readonly GetAdminSportsQueryValidator _validator = new();

    [Fact]
    public void Validate_WithAllFilters_ShouldSucceed()
    {
        var filters = new AdminSportFilters("thesportsdb", true, "Foot");

        var result = _validator.Validate(new GetAdminSportsQuery(new PaginationParams(1, 20), filters));

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Validate_WithInvalidPageSize_ShouldFail(int pageSize)
    {
        var result = _validator.Validate(new GetAdminSportsQuery(new PaginationParams(1, pageSize), new AdminSportFilters()));

        result.Errors.Should().Contain(error => error.ErrorCode == "Pagination.InvalidPageSize");
    }

    [Fact]
    public void Validate_WithNullFilters_ShouldFail()
    {
        var result = _validator.Validate(new GetAdminSportsQuery(new PaginationParams(1, 20), null!));

        result.Errors.Should().ContainSingle(error => error.ErrorCode == "AdminSportFilters.Required");
    }

    [Fact]
    public void Validate_WithUnknownProviderKey_ShouldFail()
    {
        var filters = new AdminSportFilters(ProviderKey: "sportsdb");

        var result = _validator.Validate(new GetAdminSportsQuery(new PaginationParams(1, 20), filters));

        result.Errors.Should().Contain(error => error.ErrorCode == Errors.AdminFilters.UnknownProvider.Code);
    }

    [Fact]
    public void Validate_WithKnownProviderKey_ShouldSucceed()
    {
        var filters = new AdminSportFilters(ProviderKey: "thesportsdb");

        var result = _validator.Validate(new GetAdminSportsQuery(new PaginationParams(1, 20), filters));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithTooLongSearchTerm_ShouldFail()
    {
        var filters = new AdminSportFilters(SearchTerm: new string('s', 101));

        var result = _validator.Validate(new GetAdminSportsQuery(new PaginationParams(1, 20), filters));

        result.Errors.Should().Contain(error => error.ErrorCode == "AdminSportFilters.SearchTermTooLong");
    }
}
