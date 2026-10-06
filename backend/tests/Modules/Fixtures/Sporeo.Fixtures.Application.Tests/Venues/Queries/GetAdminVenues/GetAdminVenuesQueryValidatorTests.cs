using FluentAssertions;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Venues.Queries.GetAdminVenues;
using Sporeo.Fixtures.Domain.Venues.Enums;

namespace Sporeo.Fixtures.Application.Tests.Venues.Queries.GetAdminVenues;

public class GetAdminVenuesQueryValidatorTests
{
    private readonly GetAdminVenuesQueryValidator _validator = new();

    [Fact]
    public void Validate_WithGeocodingErrorFilter_ShouldSucceed()
    {
        var filters = new AdminVenueFilters(
            HasCoordinates: false,
            GeocodingStatuses: [GeocodingStatus.NotFound, GeocodingStatus.Failed],
            Country: "Poland",
            City: "Warsaw");

        var result = _validator.Validate(new GetAdminVenuesQuery(new PaginationParams(1, 20), filters));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithUnknownGeocodingStatus_ShouldFail()
    {
        var filters = new AdminVenueFilters(GeocodingStatuses: [(GeocodingStatus)42]);

        var result = _validator.Validate(new GetAdminVenuesQuery(new PaginationParams(1, 20), filters));

        result.Errors.Should().Contain(error => error.ErrorCode == "AdminVenueFilters.InvalidGeocodingStatus");
    }

    [Fact]
    public void Validate_WithNullFilters_ShouldFail()
    {
        var result = _validator.Validate(new GetAdminVenuesQuery(new PaginationParams(1, 20), null!));

        result.Errors.Should().ContainSingle(error => error.ErrorCode == "AdminVenueFilters.Required");
    }

    [Fact]
    public void Validate_WithTooLongCity_ShouldFail()
    {
        var filters = new AdminVenueFilters(City: new string('c', 101));

        var result = _validator.Validate(new GetAdminVenuesQuery(new PaginationParams(1, 20), filters));

        result.Errors.Should().Contain(error => error.ErrorCode == "AdminVenueFilters.CityTooLong");
    }
}
