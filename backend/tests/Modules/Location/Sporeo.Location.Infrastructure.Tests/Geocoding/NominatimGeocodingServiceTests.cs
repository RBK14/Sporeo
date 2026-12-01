// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Sporeo.Location.Infrastructure.Configuration;
using Sporeo.Location.Infrastructure.Providers.Nominatim;
using Sporeo.Location.Infrastructure.Tests.Http;

namespace Sporeo.Location.Infrastructure.Tests.Geocoding;

public sealed class NominatimGeocodingServiceTests
{
    [Fact]
    public async Task GetVenueLocationAsync_WhenFound_ShouldParseResultAndQueryNormalizedAddress()
    {
        var handler = CapturingHandler.Json(
            """[{"lat":"52.2297","lon":"21.0122","address":{"road":"Main","city":"Warsaw","country":"Poland"}}]""");
        var sut = CreateSut(handler);

        var result = await sut.GetVenueLocationAsync("The National  Stadium", "Main", "Warsaw", "Poland");

        result.IsSuccess.Should().BeTrue();
        result.Value.Coordinates.Latitude.Should().BeApproximately(52.2297, 0.0001);
        result.Value.Address!.Street.Should().Be("Main");
        result.Value.Address.City.Should().Be("Warsaw");
        handler.Requests.Count.Should().Be(1);
        handler.Requests[0].Uri.Query.Should().Contain("q=national%20stadium%2C%20main%2C%20warsaw%2C%20poland");
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenEmptyResults_ShouldReturnNotFound()
    {
        var sut = CreateSut(CapturingHandler.Json("[]"));

        var result = await sut.GetVenueLocationAsync("Ghost Arena", null, "Nowhere", "Poland");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Geocoding.NotFound");
    }

    [Fact]
    public async Task GetVenueLocationAsync_ShouldRequestUpToFiveCandidates()
    {
        var handler = CapturingHandler.Json("[]");
        var sut = CreateSut(handler);

        await sut.GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");

        handler.Requests[0].Uri.Query.Should().Contain("limit=5");
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenFirstResultIsAreaAndSecondIsStadium_ShouldReturnStadiumCoordinates()
    {
        var sut = CreateSut(CapturingHandler.Json(
            """
            [
              {"lat":"52.2297","lon":"21.0122","class":"place","type":"city","addresstype":"city","address":{"city":"Warsaw","country":"Poland"}},
              {"lat":"52.2395","lon":"21.0458","class":"leisure","type":"stadium","addresstype":"leisure","address":{"city":"Warsaw","country":"Poland"}}
            ]
            """));

        var result = await sut.GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");

        result.IsSuccess.Should().BeTrue();
        result.Value.Coordinates.Latitude.Should().BeApproximately(52.2395, 0.0001);
        result.Value.Coordinates.Longitude.Should().BeApproximately(21.0458, 0.0001);
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenAllResultsAreAreas_ShouldReturnImprecise()
    {
        var sut = CreateSut(CapturingHandler.Json(
            """
            [
              {"lat":"52.2297","lon":"21.0122","class":"place","type":"city","addresstype":"city","address":{"city":"Warsaw","country":"Poland"}},
              {"lat":"52.0690","lon":"19.4797","class":"boundary","type":"administrative","addresstype":"country","address":{"country":"Poland"}}
            ]
            """));

        var result = await sut.GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Geocoding.Imprecise");
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "Geocoding.RateLimited")]
    [InlineData(HttpStatusCode.InternalServerError, "Geocoding.HttpError")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "Geocoding.HttpError")]
    public async Task GetVenueLocationAsync_WithErrorStatus_ShouldReturnMatchingError(
        HttpStatusCode statusCode,
        string expectedErrorCode)
    {
        var sut = CreateSut(CapturingHandler.Status(statusCode));

        var result = await sut.GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(expectedErrorCode);
    }

    [Fact]
    public async Task GetVenueLocationAsync_WithUnparsableCoordinates_ShouldReturnParseError()
    {
        var sut = CreateSut(
            CapturingHandler.Json("""[{"lat":"north","lon":"21.0122"}]"""));

        var result = await sut.GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Geocoding.ParseError");
    }

    [Fact]
    public async Task GetVenueLocationAsync_WithLanguage_ShouldSendAcceptLanguage()
    {
        var handler = CapturingHandler.Json("[]");
        var sut = CreateSut(handler, language: "en");

        await sut.GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");

        handler.Requests[0].Uri.Query.Should().Contain("accept-language=en");
    }

    [Fact]
    public async Task GetVenueLocationAsync_WithoutLanguage_ShouldNotSendAcceptLanguage()
    {
        var handler = CapturingHandler.Json("[]");
        var sut = CreateSut(handler);

        await sut.GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");

        handler.Requests[0].Uri.Query.Should().NotContain("accept-language");
    }

    internal static NominatimGeocodingService CreateSut(HttpMessageHandler handler, string? language = null)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://nominatim.openstreetmap.org/")
        };
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Sporeo/1.0 (location-tests; contact@sporeo.app)");

        return new NominatimGeocodingService(
            httpClient,
            Options.Create(new NominatimOptions { Language = language }),
            NullLogger<NominatimGeocodingService>.Instance);
    }
}
