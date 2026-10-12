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
    public async Task CreateLeague_WhenSportIdIsNull_ShouldReturnSportIdRequiredCode()
    {
        var validator = new CreateLeagueCommandValidator();
        var command = new CreateLeagueCommand(null!, "Premier League", null);

        var result = await validator.ValidateAsync(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorCode == Errors.League.SportIdRequired.Code);
        result.Errors.Should().NotContain(e => e.ErrorCode == "Sport.NotFound");
    }

    [Fact]
    public async Task CreateSeason_WhenLeagueIdIsNull_ShouldReturnLeagueIdRequiredCode()
    {
        var validator = new CreateSeasonCommandValidator();
        var command = new CreateSeasonCommand(null!, "2025-2026");

        var result = await validator.ValidateAsync(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorCode == Errors.Season.LeagueIdRequired.Code);
        result.Errors.Should().NotContain(e => e.ErrorCode == "League.NotFound");
    }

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
    public async Task CreateFixture_WhenSportIdIsNull_ShouldReturnSportIdRequiredCode()
    {
        var validator = new CreateFixtureCommandValidator();
        var command = new CreateFixtureCommand(null!, null, null, "Local Derby", FixtureStartDate, null);

        var result = await validator.ValidateAsync(command);

        result.Errors.Should().Contain(e => e.ErrorCode == Errors.Fixture.SportIdRequired.Code);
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
    public async Task CreateFixture_WithEmptyName_ShouldReturnEmptyNameCode()
    {
        var validator = new CreateFixtureCommandValidator();
        var command = new CreateFixtureCommand(SportId.New(), null, null, "", FixtureStartDate, null);

        var result = await validator.ValidateAsync(command);

        result.Errors.Should().Contain(e => e.ErrorCode == DomainErrors.Fixture.EmptyName.Code);
    }

    [Fact]
    public async Task CreateFixture_WithTooLongName_ShouldReturnValueTooLongCode()
    {
        var validator = new CreateFixtureCommandValidator();
        var command = new CreateFixtureCommand(SportId.New(), null, null, new string('a', 201), FixtureStartDate, null);

        var result = await validator.ValidateAsync(command);

        result.Errors.Should().Contain(e => e.ErrorCode == Errors.AdminCommands.ValueTooLongCode);
    }

    [Fact]
    public async Task CreateFixture_WithDefaultStartDate_ShouldReturnStartDateRequiredCode()
    {
        var validator = new CreateFixtureCommandValidator();
        var command = new CreateFixtureCommand(SportId.New(), null, null, "Local Derby", default, null);

        var result = await validator.ValidateAsync(command);

        result.Errors.Should().Contain(e => e.ErrorCode == Errors.Fixture.StartDateRequired.Code);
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

    [Fact]
    public async Task CreateVenue_WithEmptyName_ShouldReturnEmptyNameCode()
    {
        var result = await new CreateVenueCommandValidator().ValidateAsync(
            new CreateVenueCommand(" ", null, null, null, null, null));

        result.Errors.Should().ContainSingle(e => e.ErrorCode == DomainErrors.Venue.EmptyName.Code);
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

    [Theory]
    [InlineData(91, 21.0, "Venue.Coordinates.InvalidLatitude")]
    [InlineData(52.2, -181, "Venue.Coordinates.InvalidLongitude")]
    public async Task CreateVenue_WithOutOfRangeCoordinates_ShouldFail(double latitude, double longitude, string expectedCode)
    {
        var result = await new CreateVenueCommandValidator().ValidateAsync(
            new CreateVenueCommand("National Stadium", null, null, null, latitude, longitude));

        result.Errors.Should().ContainSingle(e => e.ErrorCode == expectedCode);
    }

    [Fact]
    public async Task CreateVenue_WithCityButNoCountry_ShouldReturnEmptyCountryCode()
    {
        var result = await new CreateVenueCommandValidator().ValidateAsync(
            new CreateVenueCommand("National Stadium", null, "Warsaw", null, null, null));

        result.Errors.Should().ContainSingle(e => e.ErrorCode == DomainErrors.Venue.Address.EmptyCountry.Code);
    }
}
