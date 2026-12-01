// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Fixtures.Commands.CreateFixture;
using Sporeo.Fixtures.Application.Leagues.Commands.CreateLeague;
using Sporeo.Fixtures.Application.Seasons.Commands.CreateSeason;
using Sporeo.Fixtures.Application.Venues.Commands.CreateVenue;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;

namespace Sporeo.Fixtures.Application.Tests.Commands.Validation;

public sealed class CreateCommandValidatorTests
{
    [Fact]
    public async Task CreateLeague_WithValidSportId_ShouldSucceed()
    {
        var validator = new CreateLeagueCommandValidator();
        var command = new CreateLeagueCommand(SportId.New(), "Premier League", "England");

        var result = await validator.ValidateAsync(command);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task CreateSeason_WithValidLeagueId_ShouldSucceed()
    {
        var validator = new CreateSeasonCommandValidator();
        var command = new CreateSeasonCommand(LeagueId.New(), "2025-2026");

        var result = await validator.ValidateAsync(command);

        result.IsValid.Should().BeTrue();
    }

    private static readonly DateTimeOffset FixtureStartDate = new(2026, 11, 1, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task CreateFixture_WithSportOnly_ShouldSucceed()
    {
        var validator = new CreateFixtureCommandValidator();
        var command = new CreateFixtureCommand(SportId.New(), null, null, "Local Derby", FixtureStartDate, null);

        var result = await validator.ValidateAsync(command);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task CreateFixture_WithSeasonWithoutLeague_ShouldReturnLeagueIdRequiredForSeasonCode()
    {
        var validator = new CreateFixtureCommandValidator();
        var command = new CreateFixtureCommand(SportId.New(), null, SeasonId.New(), "Local Derby", FixtureStartDate, null);

        var result = await validator.ValidateAsync(command);

        result.Errors.Should().Contain(e => e.ErrorCode == Errors.Fixture.LeagueIdRequiredForSeason.Code);
    }

    [Fact]
    public async Task CreateVenue_WithNameOnly_ShouldSucceed()
    {
        var result = await new CreateVenueCommandValidator().ValidateAsync(
            new CreateVenueCommand("Local Pitch", null, null, null, null, null));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task CreateVenue_WithFullLocation_ShouldSucceed()
    {
        var result = await new CreateVenueCommandValidator().ValidateAsync(
            new CreateVenueCommand("National Stadium", "Main St 1", "Warsaw", "Poland", 52.2, 21.0));

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(52.2, null, "Longitude")]
    [InlineData(null, 21.0, "Latitude")]
    public async Task CreateVenue_WithSingleCoordinate_ShouldReturnFieldRequiredCode(
        double? latitude,
        double? longitude,
        string missingProperty)
    {
        var result = await new CreateVenueCommandValidator().ValidateAsync(
            new CreateVenueCommand("National Stadium", null, null, null, latitude, longitude));

        result.Errors.Should().ContainSingle(e =>
            e.ErrorCode == Errors.AdminCommands.FieldRequired.Code && e.PropertyName == missingProperty);
    }

    [Fact]
    public async Task CreateVenue_WithCityButNoCountry_ShouldReturnEmptyCountryCode()
    {
        var result = await new CreateVenueCommandValidator().ValidateAsync(
            new CreateVenueCommand("National Stadium", null, "Warsaw", null, null, null));

        result.Errors.Should().ContainSingle(e => e.ErrorCode == DomainErrors.Venue.Address.EmptyCountry.Code);
    }
}
