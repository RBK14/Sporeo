// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Sporeo.Location.Core.Search.Queries.AutocompleteLocations;
using Sporeo.Location.Core.Search.Queries.GetLocationDetails;

namespace Sporeo.Location.Core.Tests.Search;

public sealed class SearchQueryValidatorTests
{
    private const string SessionToken = "6f1c2c1e-6c0a-4d8e-9b8a-1f2e3d4c5b6a";
    private const string PlaceId = "ChIJ0RhONcBEFkcRv4pHdrW2a7Q";

    private readonly AutocompleteLocationsQueryValidator _autocompleteValidator = new();
    private readonly GetLocationDetailsQueryValidator _detailsValidator = new();

    [Theory]
    [InlineData(null)]
    [InlineData("pl")]
    [InlineData("en-GB")]
    [InlineData("zh-Hant")]
    public void AutocompleteValidator_WithValidQuery_ShouldPass(string? languageCode)
    {
        var result = _autocompleteValidator.Validate(new AutocompleteLocationsQuery("Krak", SessionToken, languageCode));

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AutocompleteValidator_WithBlankInput_ShouldReturnInputRequired(string input)
    {
        var result = _autocompleteValidator.Validate(new AutocompleteLocationsQuery(input, SessionToken, null));

        result.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be("Search.InputRequired");
    }

    [Fact]
    public void AutocompleteValidator_WithTooLongInput_ShouldReturnInputTooLong()
    {
        var result = _autocompleteValidator.Validate(new AutocompleteLocationsQuery(new string('a', 201), SessionToken, null));

        result.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be("Search.InputTooLong");
    }

    [Fact]
    public void AutocompleteValidator_WithInputPaddedToTheLimit_ShouldPass()
    {
        var result = _autocompleteValidator.Validate(
            new AutocompleteLocationsQuery($"  {new string('a', 200)}  ", SessionToken, null));

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("", "Search.SessionTokenRequired")]
    [InlineData("token with spaces", "Search.InvalidSessionToken")]
    [InlineData("token/../path", "Search.InvalidSessionToken")]
    [InlineData("token\n", "Search.InvalidSessionToken")]
    [InlineData("0123456789012345678901234567890123456", "Search.InvalidSessionToken")]
    public void AutocompleteValidator_WithInvalidSessionToken_ShouldReturnError(string sessionToken, string expectedCode)
    {
        var result = _autocompleteValidator.Validate(new AutocompleteLocationsQuery("Krak", sessionToken, null));

        result.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be(expectedCode);
    }

    [Theory]
    [InlineData("p")]
    [InlineData("polish")]
    [InlineData("pl_PL")]
    [InlineData("pl&key=x")]
    public void AutocompleteValidator_WithInvalidLanguageCode_ShouldReturnInvalidLanguageCode(string languageCode)
    {
        var result = _autocompleteValidator.Validate(new AutocompleteLocationsQuery("Krak", SessionToken, languageCode));

        result.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be("Search.InvalidLanguageCode");
    }

    [Fact]
    public void DetailsValidator_WithValidQuery_ShouldPass()
    {
        var result = _detailsValidator.Validate(new GetLocationDetailsQuery(PlaceId, SessionToken, "pl"));

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("", "Search.PlaceIdRequired")]
    [InlineData("..", "Search.InvalidPlaceId")]
    [InlineData("ChIJ?fields=*", "Search.InvalidPlaceId")]
    public void DetailsValidator_WithInvalidPlaceId_ShouldReturnError(string placeId, string expectedCode)
    {
        var result = _detailsValidator.Validate(new GetLocationDetailsQuery(placeId, SessionToken, null));

        result.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be(expectedCode);
    }

    [Fact]
    public void DetailsValidator_WithTooLongPlaceId_ShouldReturnInvalidPlaceId()
    {
        var result = _detailsValidator.Validate(new GetLocationDetailsQuery(new string('a', 257), SessionToken, null));

        result.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be("Search.InvalidPlaceId");
    }

    [Fact]
    public void DetailsValidator_WithoutSessionToken_ShouldReturnSessionTokenRequired()
    {
        var result = _detailsValidator.Validate(new GetLocationDetailsQuery(PlaceId, "", null));

        result.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be("Search.SessionTokenRequired");
    }
}
