// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Sporeo.Fixtures.Infrastructure.Integration.Providers.TheSportsDb;

namespace Sporeo.Fixtures.Infrastructure.Integration.Tests.Providers.TheSportsDb;

public sealed class TheSportsDbFixtureMapperTests
{
    private readonly TheSportsDbFixtureMapper _sut = new(NullLogger<TheSportsDbFixtureMapper>.Instance);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void MapToDto_WhenIdVenueIsMissing_ShouldReturnVenueWithoutProviderId(string? idVenue)
    {
        var apiEvent = BuildEvent(idVenue: idVenue, strVenue: "Campos de Sport de El Sardinero");

        var result = _sut.MapToDto(apiEvent, "events/1.json");

        result.DropReason.Should().BeNull();
        result.Dto!.Venue.Should().NotBeNull();
        result.Dto.Venue!.ProviderId.Should().BeNull();
        result.Dto.Venue.Name.Should().Be("Campos de Sport de El Sardinero");
    }

    [Fact]
    public void MapToDto_WhenIdVenueIsPresent_ShouldKeepProviderId()
    {
        var apiEvent = BuildEvent(idVenue: "5678", strVenue: "Anfield");

        var result = _sut.MapToDto(apiEvent, "events/1.json");

        result.Dto!.Venue!.ProviderId.Should().Be("5678");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void MapToDto_WhenStrVenueIsEmpty_ShouldReturnNoVenue(string? strVenue)
    {
        var apiEvent = BuildEvent(idVenue: "5678", strVenue: strVenue);

        var result = _sut.MapToDto(apiEvent, "events/1.json");

        result.Dto!.Venue.Should().BeNull();
    }

    private static TheSportsDbEvent BuildEvent(
        string? idVenue = null,
        string? strVenue = null) =>
        new(
            IdEvent: "1",
            StrEvent: "Home vs Away",
            DateEvent: "2026-03-15",
            StrTimestamp: "2026-03-15T18:30:00Z",
            StrTime: null,
            StrSeason: "2025-2026",
            StrStatus: "NS",
            IdVenue: idVenue,
            StrVenue: strVenue,
            StrCountry: null);
}
