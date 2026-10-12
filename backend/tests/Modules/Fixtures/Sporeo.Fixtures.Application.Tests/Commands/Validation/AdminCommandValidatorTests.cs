using FluentAssertions;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Fixtures.Commands.ChangeFixtureStatus;
using Sporeo.Fixtures.Application.Fixtures.Commands.UpdateFixtureMetadata;
using Sporeo.Fixtures.Application.Leagues.Commands.CreateLeague;
using Sporeo.Fixtures.Application.Leagues.Commands.UpdateLeagueMetadata;
using Sporeo.Fixtures.Application.Seasons.Commands.CreateSeason;
using Sporeo.Fixtures.Application.Sports.Commands.CreateSport;
using Sporeo.Fixtures.Application.Sports.Commands.UpdateSport;
using Sporeo.Fixtures.Application.Venues.Commands.CreateVenue;
using Sporeo.Fixtures.Application.Venues.Commands.RetryVenueGeocoding;
using Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueCoordinates;
using Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueMetadata;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;
using FieldLengths = Sporeo.Fixtures.Domain.Common.FieldLengths;

namespace Sporeo.Fixtures.Application.Tests.Commands.Validation;

public sealed class AdminCommandValidatorTests
{
    private static readonly DateTimeOffset StartDate = new(2026, 11, 1, 18, 0, 0, TimeSpan.Zero);

    public static TheoryData<string, Func<Task<FluentValidation.Results.ValidationResult>>> TooLongValues => new()
    {
        { "fixture name", () => new UpdateFixtureMetadataCommandValidator().ValidateAsync(
            new UpdateFixtureMetadataCommand(FixtureId.New(), new UpdateFixtureMetadataDto(TooLong(FieldLengths.FixtureName), StartDate, null))) },
        { "league name", () => new UpdateLeagueMetadataCommandValidator().ValidateAsync(
            new UpdateLeagueMetadataCommand(LeagueId.New(), new UpdateLeagueMetadataDto(TooLong(FieldLengths.LeagueName), null))) },
        { "league country", () => new UpdateLeagueMetadataCommandValidator().ValidateAsync(
            new UpdateLeagueMetadataCommand(LeagueId.New(), new UpdateLeagueMetadataDto("Ekstraklasa", TooLong(FieldLengths.Country)))) },
        { "sport name", () => new UpdateSportCommandValidator().ValidateAsync(
            new UpdateSportCommand(SportId.New(), new UpdateSportDto(TooLong(FieldLengths.SportName)))) },
        { "venue street", () => new UpdateVenueCoordinatesCommandValidator().ValidateAsync(
            new UpdateVenueCoordinatesCommand(VenueId.New(), new UpdateVenueCoordinatesDto(52.2, 21.0, TooLong(FieldLengths.Street), null, "Poland"))) },
        { "venue city", () => new UpdateVenueCoordinatesCommandValidator().ValidateAsync(
            new UpdateVenueCoordinatesCommand(VenueId.New(), new UpdateVenueCoordinatesDto(52.2, 21.0, null, TooLong(FieldLengths.City), "Poland"))) },
        { "venue country", () => new UpdateVenueCoordinatesCommandValidator().ValidateAsync(
            new UpdateVenueCoordinatesCommand(VenueId.New(), new UpdateVenueCoordinatesDto(52.2, 21.0, null, null, TooLong(FieldLengths.Country)))) },
        { "created league name", () => new CreateLeagueCommandValidator().ValidateAsync(
            new CreateLeagueCommand(SportId.New(), TooLong(FieldLengths.LeagueName), null)) },
        { "created league country", () => new CreateLeagueCommandValidator().ValidateAsync(
            new CreateLeagueCommand(SportId.New(), "Ekstraklasa", TooLong(FieldLengths.Country))) },
        { "created sport name", () => new CreateSportCommandValidator().ValidateAsync(
            new CreateSportCommand(TooLong(FieldLengths.SportName))) },
        { "created season name", () => new CreateSeasonCommandValidator().ValidateAsync(
            new CreateSeasonCommand(LeagueId.New(), TooLong(FieldLengths.SeasonName))) },
        { "venue name", () => new UpdateVenueMetadataCommandValidator().ValidateAsync(
            new UpdateVenueMetadataCommand(VenueId.New(), new UpdateVenueMetadataDto(TooLong(FieldLengths.VenueName)))) },
        { "created venue name", () => new CreateVenueCommandValidator().ValidateAsync(
            new CreateVenueCommand(TooLong(FieldLengths.VenueName), null, null, null, null, null)) },
        { "created venue street", () => new CreateVenueCommandValidator().ValidateAsync(
            new CreateVenueCommand("Arena", TooLong(FieldLengths.Street), null, "Poland", null, null)) },
        { "created venue city", () => new CreateVenueCommandValidator().ValidateAsync(
            new CreateVenueCommand("Arena", null, TooLong(FieldLengths.City), "Poland", null, null)) },
        { "created venue country", () => new CreateVenueCommandValidator().ValidateAsync(
            new CreateVenueCommand("Arena", null, null, TooLong(FieldLengths.Country), null, null)) }
    };

    [Theory]
    [MemberData(nameof(TooLongValues))]
    public async Task Validators_WithValueLongerThanItsColumn_ShouldReturnValueTooLongCode(
        string field,
        Func<Task<FluentValidation.Results.ValidationResult>> validate)
    {
        var result = await validate();

        result.Errors.Should().ContainSingle(e => e.ErrorCode == Errors.AdminCommands.ValueTooLongCode, field);
    }

    [Fact]
    public async Task Validators_WithValueAtItsColumnLength_ShouldSucceed()
    {
        var result = await new UpdateFixtureMetadataCommandValidator().ValidateAsync(
            new UpdateFixtureMetadataCommand(FixtureId.New(), new UpdateFixtureMetadataDto(new string('a', FieldLengths.FixtureName), StartDate, null)));

        result.IsValid.Should().BeTrue();
    }

    private static string TooLong(int maxLength) => new('a', maxLength + 1);

    [Fact]
    public async Task UpdateFixtureMetadata_WithEmptyName_ShouldReturnEmptyNameCode()
    {
        var command = new UpdateFixtureMetadataCommand(FixtureId.New(), new UpdateFixtureMetadataDto(" ", StartDate, null));

        var result = await new UpdateFixtureMetadataCommandValidator().ValidateAsync(command);

        result.Errors.Should().ContainSingle(e => e.ErrorCode == DomainErrors.Fixture.EmptyName.Code);
    }

    [Fact]
    public async Task UpdateFixtureMetadata_WithoutPayload_ShouldReturnPayloadRequiredCode()
    {
        var command = new UpdateFixtureMetadataCommand(FixtureId.New(), null!);

        var result = await new UpdateFixtureMetadataCommandValidator().ValidateAsync(command);

        result.Errors.Should().ContainSingle(e => e.ErrorCode == Errors.AdminCommands.PayloadRequired.Code);
    }

    [Fact]
    public async Task UpdateFixtureMetadata_WithValidData_ShouldSucceed()
    {
        var command = new UpdateFixtureMetadataCommand(FixtureId.New(), new UpdateFixtureMetadataDto("Home vs Away", StartDate, VenueId.New()));

        var result = await new UpdateFixtureMetadataCommandValidator().ValidateAsync(command);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ChangeFixtureStatus_WithUndefinedStatus_ShouldReturnInvalidStatusCode()
    {
        var command = new ChangeFixtureStatusCommand(FixtureId.New(), (FixtureStatus)42);

        var result = await new ChangeFixtureStatusCommandValidator().ValidateAsync(command);

        result.Errors.Should().ContainSingle(e => e.ErrorCode == Errors.Fixture.InvalidStatus.Code);
    }

    [Fact]
    public async Task ChangeFixtureStatus_WithKnownStatus_ShouldSucceed()
    {
        var command = new ChangeFixtureStatusCommand(FixtureId.New(), FixtureStatus.Postponed);

        var result = await new ChangeFixtureStatusCommandValidator().ValidateAsync(command);

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(-90.1, 0, "Venue.Coordinates.InvalidLatitude")]
    [InlineData(90.1, 0, "Venue.Coordinates.InvalidLatitude")]
    [InlineData(0, -180.1, "Venue.Coordinates.InvalidLongitude")]
    [InlineData(0, 180.1, "Venue.Coordinates.InvalidLongitude")]
    public async Task UpdateVenueCoordinates_WithOutOfRangeCoordinates_ShouldFail(double latitude, double longitude, string expectedCode)
    {
        var command = new UpdateVenueCoordinatesCommand(
            VenueId.New(),
            new UpdateVenueCoordinatesDto(latitude, longitude, null, null, null));

        var result = await new UpdateVenueCoordinatesCommandValidator().ValidateAsync(command);

        result.Errors.Should().ContainSingle(e => e.ErrorCode == expectedCode);
    }

    [Fact]
    public async Task UpdateVenueCoordinates_WithCityButNoCountry_ShouldReturnEmptyCountryCode()
    {
        var command = new UpdateVenueCoordinatesCommand(
            VenueId.New(),
            new UpdateVenueCoordinatesDto(52.2, 21.0, null, "Warsaw", null));

        var result = await new UpdateVenueCoordinatesCommandValidator().ValidateAsync(command);

        result.Errors.Should().ContainSingle(e => e.ErrorCode == DomainErrors.Venue.Address.EmptyCountry.Code);
    }

    [Fact]
    public async Task UpdateVenueCoordinates_WithCoordinatesOnly_ShouldSucceed()
    {
        var command = new UpdateVenueCoordinatesCommand(
            VenueId.New(),
            new UpdateVenueCoordinatesDto(52.2, 21.0, null, null, null));

        var result = await new UpdateVenueCoordinatesCommandValidator().ValidateAsync(command);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task RetryVenueGeocoding_WithoutVenues_ShouldReturnEmptyCode()
    {
        var result = await new RetryVenueGeocodingCommandValidator().ValidateAsync(new RetryVenueGeocodingCommand([]));

        result.Errors.Should().ContainSingle(e => e.ErrorCode == Errors.Venue.GeocodingRetryEmpty.Code);
    }

    [Fact]
    public async Task RetryVenueGeocoding_WithTooManyVenues_ShouldReturnTooManyCode()
    {
        var venueIds = Enumerable.Range(0, Errors.Venue.MaxGeocodingRetryVenues + 1).Select(_ => VenueId.New()).ToList();

        var result = await new RetryVenueGeocodingCommandValidator().ValidateAsync(new RetryVenueGeocodingCommand(venueIds));

        result.Errors.Should().ContainSingle(e => e.ErrorCode == Errors.Venue.GeocodingRetryTooMany.Code);
    }

    [Fact]
    public async Task RetryVenueGeocoding_WithDuplicatesWithinLimit_ShouldSucceed()
    {
        var venueId = VenueId.New();
        var venueIds = Enumerable.Repeat(venueId, Errors.Venue.MaxGeocodingRetryVenues + 1).ToList();

        var result = await new RetryVenueGeocodingCommandValidator().ValidateAsync(new RetryVenueGeocodingCommand(venueIds));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task UpdateLeagueMetadata_WithEmptyName_ShouldReturnEmptyNameCode()
    {
        var command = new UpdateLeagueMetadataCommand(LeagueId.New(), new UpdateLeagueMetadataDto("", "Poland"));

        var result = await new UpdateLeagueMetadataCommandValidator().ValidateAsync(command);

        result.Errors.Should().ContainSingle(e => e.ErrorCode == DomainErrors.League.EmptyName.Code);
    }

    [Fact]
    public async Task UpdateVenueMetadata_WithEmptyName_ShouldReturnEmptyNameCode()
    {
        var command = new UpdateVenueMetadataCommand(VenueId.New(), new UpdateVenueMetadataDto(" "));

        var result = await new UpdateVenueMetadataCommandValidator().ValidateAsync(command);

        result.Errors.Should().ContainSingle(e => e.ErrorCode == DomainErrors.Venue.EmptyName.Code);
    }

    [Fact]
    public async Task UpdateVenueMetadata_WithoutPayload_ShouldReturnPayloadRequiredCode()
    {
        var command = new UpdateVenueMetadataCommand(VenueId.New(), null!);

        var result = await new UpdateVenueMetadataCommandValidator().ValidateAsync(command);

        result.Errors.Should().ContainSingle(e => e.ErrorCode == Errors.AdminCommands.PayloadRequired.Code);
    }

    [Fact]
    public async Task UpdateSport_WithEmptyName_ShouldReturnEmptyNameCode()
    {
        var command = new UpdateSportCommand(SportId.New(), new UpdateSportDto(""));

        var result = await new UpdateSportCommandValidator().ValidateAsync(command);

        result.Errors.Should().ContainSingle(e => e.ErrorCode == DomainErrors.Sport.EmptyName.Code);
    }
}
