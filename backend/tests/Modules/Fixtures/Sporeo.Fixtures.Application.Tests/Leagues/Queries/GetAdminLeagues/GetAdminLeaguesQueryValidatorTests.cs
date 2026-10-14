using FluentAssertions;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagues;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Application.Tests.Leagues.Queries.GetAdminLeagues;

public class GetAdminLeaguesQueryValidatorTests
{
    private readonly GetAdminLeaguesQueryValidator _validator = new();

    [Fact]
    public void Validate_WithAllFilters_ShouldSucceed()
    {
        var filters = new AdminLeagueFilters(SportId.New(), true, false, "thesportsdb", true, "Premier");

        var result = _validator.Validate(new GetAdminLeaguesQuery(new PaginationParams(1, 20), filters));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithInvalidPageSize_ShouldFail()
    {
        var result = _validator.Validate(new GetAdminLeaguesQuery(new PaginationParams(1, 0), new AdminLeagueFilters()));

        result.Errors.Should().Contain(error => error.ErrorCode == "Pagination.InvalidPageSize");
    }

    [Fact]
    public void Validate_WithNullFilters_ShouldFail()
    {
        var result = _validator.Validate(new GetAdminLeaguesQuery(new PaginationParams(1, 20), null!));

        result.Errors.Should().ContainSingle(error => error.ErrorCode == "AdminLeagueFilters.Required");
    }

    [Fact]
    public void Validate_WithUnknownProviderKey_ShouldFail()
    {
        var filters = new AdminLeagueFilters(ProviderKey: "sportsdb");

        var result = _validator.Validate(new GetAdminLeaguesQuery(new PaginationParams(1, 20), filters));

        result.Errors.Should().Contain(error => error.ErrorCode == Errors.AdminFilters.UnknownProvider.Code);
    }

    [Fact]
    public void Validate_WithKnownProviderKey_ShouldSucceed()
    {
        var filters = new AdminLeagueFilters(ProviderKey: "thesportsdb");

        var result = _validator.Validate(new GetAdminLeaguesQuery(new PaginationParams(1, 20), filters));

        result.IsValid.Should().BeTrue();
    }
}
