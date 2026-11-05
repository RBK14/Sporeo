using FluentAssertions;
using Sporeo.Location.Core.Geocoding.Model;

namespace Sporeo.Location.Core.Tests.Geocoding;

public class GeocodingAddressTests
{
    [Fact]
    public void Create_WithValidValues_ShouldSucceed()
    {
        var result = GeocodingAddress.Create("Main St 1", "Warsaw", "Poland");

        result.IsSuccess.Should().BeTrue();
        result.Value.Street.Should().Be("Main St 1");
        result.Value.City.Should().Be("Warsaw");
        result.Value.Country.Should().Be("Poland");
    }

    [Fact]
    public void Create_WithNullStreet_ShouldSucceed()
    {
        var result = GeocodingAddress.Create(null, "Warsaw", "Poland");

        result.IsSuccess.Should().BeTrue();
        result.Value.Street.Should().BeNull();
        result.Value.City.Should().Be("Warsaw");
        result.Value.Country.Should().Be("Poland");
    }

    [Fact]
    public void Create_WithCountryOnly_ShouldSucceed()
    {
        var result = GeocodingAddress.Create(null, null, "England");

        result.IsSuccess.Should().BeTrue();
        result.Value.Street.Should().BeNull();
        result.Value.City.Should().BeNull();
        result.Value.Country.Should().Be("England");
    }

    [Theory]
    [InlineData(" ", "Warsaw", "Poland", "GeocodingAddress.EmptyStreet")]
    [InlineData(null, " ", "Poland", "GeocodingAddress.EmptyCity")]
    [InlineData(null, "Warsaw", " ", "GeocodingAddress.EmptyCountry")]
    [InlineData(null, "Warsaw", null, "GeocodingAddress.EmptyCountry")]
    public void Create_WithInvalidValues_ShouldFail(
        string? street,
        string? city,
        string? country,
        string expectedErrorCode)
    {
        var result = GeocodingAddress.Create(street, city!, country!);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(expectedErrorCode);
    }

    [Fact]
    public void Equals_WithSameValues_ShouldBeEqual()
    {
        var left = GeocodingAddress.Create("Main St 1", "Warsaw", "Poland").Value;
        var right = GeocodingAddress.Create("Main St 1", "Warsaw", "Poland").Value;

        left.Should().Be(right);
    }
}
