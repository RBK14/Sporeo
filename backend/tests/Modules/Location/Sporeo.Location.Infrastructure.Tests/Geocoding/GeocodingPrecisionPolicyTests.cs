using FluentAssertions;
using Sporeo.Location.Infrastructure.Providers;

namespace Sporeo.Location.Infrastructure.Tests.Geocoding;

public sealed class GeocodingPrecisionPolicyTests
{
    [Theory]
    [InlineData("country")]
    [InlineData("state")]
    [InlineData("county")]
    [InlineData("city")]
    [InlineData("town")]
    [InlineData("village")]
    [InlineData("suburb")]
    [InlineData("postcode")]
    public void IsPreciseNominatim_WhenAddressTypeIsArea_ShouldBeImprecise(string addressType)
    {
        GeocodingPrecisionPolicy.IsPreciseNominatim(null, null, addressType).Should().BeFalse();
    }

    [Fact]
    public void IsPreciseNominatim_WhenClassIsBoundary_ShouldBeImprecise()
    {
        GeocodingPrecisionPolicy.IsPreciseNominatim("boundary", "administrative", null).Should().BeFalse();
    }

    [Fact]
    public void IsPreciseNominatim_WhenClassIsPlaceAndTypeIsCity_ShouldBeImprecise()
    {
        GeocodingPrecisionPolicy.IsPreciseNominatim("place", "city", null).Should().BeFalse();
    }

    [Fact]
    public void IsPreciseNominatim_WhenClassIsPlaceAndTypeIsHouse_ShouldBePrecise()
    {
        GeocodingPrecisionPolicy.IsPreciseNominatim("place", "house", null).Should().BeTrue();
    }

    [Fact]
    public void IsPreciseNominatim_WhenStadium_ShouldBePrecise()
    {
        GeocodingPrecisionPolicy.IsPreciseNominatim("leisure", "stadium", "leisure").Should().BeTrue();
    }

    [Fact]
    public void IsPreciseNominatim_WhenResidentialRoad_ShouldBePrecise()
    {
        GeocodingPrecisionPolicy.IsPreciseNominatim("highway", "residential", "road").Should().BeTrue();
    }

    [Fact]
    public void IsPreciseNominatim_WhenAllFieldsMissing_ShouldBePrecise()
    {
        GeocodingPrecisionPolicy.IsPreciseNominatim(null, null, null).Should().BeTrue();
    }

    public static TheoryData<string[]?> ImpreciseGoogleTypes => new()
    {
        new[] { "country", "political" },
        new[] { "locality", "political" },
        new[] { "administrative_area_level_1", "political" },
        new[] { "postal_code" },
        new[] { "political" }
    };

    public static TheoryData<string[]?> PreciseGoogleTypes => new()
    {
        new[] { "establishment", "point_of_interest", "stadium" },
        new[] { "premise" },
        new[] { "street_address" },
        new[] { "route" },
        null
    };

    [Theory]
    [MemberData(nameof(ImpreciseGoogleTypes))]
    public void IsPreciseGoogle_WhenTypesAreArea_ShouldBeImprecise(string[]? types)
    {
        GeocodingPrecisionPolicy.IsPreciseGoogle(types).Should().BeFalse();
    }

    [Theory]
    [MemberData(nameof(PreciseGoogleTypes))]
    public void IsPreciseGoogle_WhenTypesAreNotArea_ShouldBePrecise(string[]? types)
    {
        GeocodingPrecisionPolicy.IsPreciseGoogle(types).Should().BeTrue();
    }
}
