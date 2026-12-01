// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Sporeo.Location.Core.Geocoding.Model;

namespace Sporeo.Location.Core.Tests.Geocoding;

public class GeocodingAddressTests
{
    [Fact]
    public void TryCreate_WithValidValues_ShouldReturnAddress()
    {
        var result = GeocodingAddress.TryCreate("Main St 1", "Warsaw", "Poland");

        result.Should().NotBeNull();
        result!.Street.Should().Be("Main St 1");
        result.City.Should().Be("Warsaw");
        result.Country.Should().Be("Poland");
    }

    [Fact]
    public void TryCreate_WithNullStreet_ShouldReturnAddress()
    {
        var result = GeocodingAddress.TryCreate(null, "Warsaw", "Poland");

        result.Should().NotBeNull();
        result!.Street.Should().BeNull();
        result.City.Should().Be("Warsaw");
        result.Country.Should().Be("Poland");
    }

    [Fact]
    public void TryCreate_WithCountryOnly_ShouldReturnAddress()
    {
        var result = GeocodingAddress.TryCreate(null, null, "England");

        result.Should().NotBeNull();
        result!.Street.Should().BeNull();
        result.City.Should().BeNull();
        result.Country.Should().Be("England");
    }

    [Theory]
    [InlineData(" ", "Warsaw", "Poland")]
    [InlineData(null, " ", "Poland")]
    [InlineData(null, "Warsaw", " ")]
    [InlineData(null, "Warsaw", null)]
    public void TryCreate_WithInvalidValues_ShouldReturnNull(string? street, string? city, string? country)
    {
        var result = GeocodingAddress.TryCreate(street, city, country);

        result.Should().BeNull();
    }

    [Fact]
    public void Equals_WithSameValues_ShouldBeEqual()
    {
        var left = GeocodingAddress.TryCreate("Main St 1", "Warsaw", "Poland");
        var right = GeocodingAddress.TryCreate("Main St 1", "Warsaw", "Poland");

        left.Should().Be(right);
    }
}
