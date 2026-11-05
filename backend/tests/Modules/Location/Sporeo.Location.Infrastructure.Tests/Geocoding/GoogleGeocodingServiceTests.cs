using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Sporeo.Location.Infrastructure.Configuration;
using Sporeo.Location.Infrastructure.Providers.Google;
using Sporeo.Location.Infrastructure.Tests.Http;

namespace Sporeo.Location.Infrastructure.Tests.Geocoding;

public sealed class GoogleGeocodingServiceTests
{
    internal const string FoundResponse =
        """
        {
          "status": "OK",
          "results": [
            {
              "geometry": { "location": { "lat": 52.2395, "lng": 21.0458 } },
              "address_components": [
                { "long_name": "1", "types": ["street_number"] },
                { "long_name": "Aleja Księcia Józefa Poniatowskiego", "types": ["route"] },
                { "long_name": "Warsaw", "types": ["locality", "political"] },
                { "long_name": "Poland", "types": ["country", "political"] }
              ]
            }
          ]
        }
        """;

    [Fact]
    public async Task GetVenueLocationAsync_WhenFound_ShouldMapCoordinatesAndAddress()
    {
        var handler = CapturingHandler.Json(FoundResponse);
        var sut = CreateSut(handler);

        var result = await sut.GetVenueLocationAsync("The National Stadium", null, "Warsaw", "Poland");

        result.IsSuccess.Should().BeTrue();
        result.Value.Coordinates.Latitude.Should().BeApproximately(52.2395, 0.0001);
        result.Value.Coordinates.Longitude.Should().BeApproximately(21.0458, 0.0001);
        result.Value.Address!.Street.Should().Be("Aleja Księcia Józefa Poniatowskiego");
        result.Value.Address.City.Should().Be("Warsaw");
        result.Value.Address.Country.Should().Be("Poland");
        handler.Requests[0].Uri.AbsolutePath.Should().Be("/maps/api/geocode/json");
        handler.Requests[0].Uri.Query.Should().Contain("address=national%20stadium%2C%20warsaw%2C%20poland");
    }

    [Fact]
    public async Task GetVenueLocationAsync_ShouldNotPutApiKeyInRequestBuiltByService()
    {
        var handler = CapturingHandler.Json(FoundResponse);
        var sut = CreateSut(handler);

        await sut.GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");

        handler.Requests[0].Uri.Query.Should().NotContain("key=");
    }

    [Fact]
    public async Task GetVenueLocationAsync_WithLanguage_ShouldSendLanguage()
    {
        var handler = CapturingHandler.Json(FoundResponse);
        var sut = CreateSut(handler, language: "en");

        await sut.GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");

        handler.Requests[0].Uri.Query.Should().Contain("language=en");
    }

    [Fact]
    public async Task GetVenueLocationAsync_WithPostalTownOnly_ShouldUsePostalTownAsCity()
    {
        var sut = CreateSut(CapturingHandler.Json(
            """
            {
              "status": "OK",
              "results": [
                {
                  "geometry": { "location": { "lat": 53.4631, "lng": -2.2913 } },
                  "address_components": [
                    { "long_name": "Manchester", "types": ["postal_town"] },
                    { "long_name": "United Kingdom", "types": ["country", "political"] }
                  ]
                }
              ]
            }
            """));

        var result = await sut.GetVenueLocationAsync("Old Trafford", null, null, "United Kingdom");

        result.IsSuccess.Should().BeTrue();
        result.Value.Address!.Street.Should().BeNull();
        result.Value.Address.City.Should().Be("Manchester");
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenFirstResultIsLocalityAndSecondIsEstablishment_ShouldReturnEstablishment()
    {
        var sut = CreateSut(CapturingHandler.Json(
            """
            {
              "status": "OK",
              "results": [
                {
                  "geometry": { "location": { "lat": 52.2297, "lng": 21.0122 } },
                  "address_components": [
                    { "long_name": "Warsaw", "types": ["locality", "political"] },
                    { "long_name": "Poland", "types": ["country", "political"] }
                  ],
                  "types": ["locality", "political"]
                },
                {
                  "geometry": { "location": { "lat": 52.2395, "lng": 21.0458 } },
                  "address_components": [
                    { "long_name": "Warsaw", "types": ["locality", "political"] },
                    { "long_name": "Poland", "types": ["country", "political"] }
                  ],
                  "types": ["establishment", "point_of_interest", "stadium"]
                }
              ]
            }
            """));

        var result = await sut.GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");

        result.IsSuccess.Should().BeTrue();
        result.Value.Coordinates.Latitude.Should().BeApproximately(52.2395, 0.0001);
        result.Value.Coordinates.Longitude.Should().BeApproximately(21.0458, 0.0001);
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenOnlyCountryResult_ShouldReturnImprecise()
    {
        var sut = CreateSut(CapturingHandler.Json(
            """
            {
              "status": "OK",
              "results": [
                {
                  "geometry": { "location": { "lat": 51.919438, "lng": 19.145136 } },
                  "address_components": [
                    { "long_name": "Poland", "types": ["country", "political"] }
                  ],
                  "types": ["country", "political"]
                }
              ]
            }
            """));

        var result = await sut.GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Geocoding.Imprecise");
    }

    [Theory]
    [InlineData("""{"status":"ZERO_RESULTS","results":[]}""", "Geocoding.NotFound")]
    [InlineData("""{"status":"OK","results":[]}""", "Geocoding.NotFound")]
    [InlineData("""{"status":"OVER_QUERY_LIMIT","results":[]}""", "Geocoding.RateLimited")]
    [InlineData("""{"status":"OVER_DAILY_LIMIT","results":[]}""", "Geocoding.ProviderRejected")]
    [InlineData("""{"status":"REQUEST_DENIED","error_message":"The provided API key is invalid.","results":[]}""", "Geocoding.ProviderRejected")]
    [InlineData("""{"status":"INVALID_REQUEST","results":[]}""", "Geocoding.ProviderRejected")]
    [InlineData("""{"status":"UNKNOWN_ERROR","results":[]}""", "Geocoding.HttpError")]
    [InlineData("""{"status":"OK","results":[{"geometry":{}}]}""", "Geocoding.ParseError")]
    [InlineData("""{"status":"OK","results":[{"geometry":{"location":{"lat":95.0,"lng":21.0}}}]}""", "Coordinates.InvalidLatitude")]
    public async Task GetVenueLocationAsync_WithStatus_ShouldReturnMatchingError(string json, string expectedErrorCode)
    {
        var sut = CreateSut(CapturingHandler.Json(json));

        var result = await sut.GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(expectedErrorCode);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "Geocoding.RateLimited")]
    [InlineData(HttpStatusCode.InternalServerError, "Geocoding.HttpError")]
    [InlineData(HttpStatusCode.Forbidden, "Geocoding.HttpError")]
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
    public async Task GetVenueLocationAsync_WithMalformedJson_ShouldReturnExceptionError()
    {
        var sut = CreateSut(CapturingHandler.Json("not json"));

        var result = await sut.GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Geocoding.Exception");
    }

    internal static GoogleGeocodingService CreateSut(HttpMessageHandler handler, string? language = null)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://maps.googleapis.com/maps/api/")
        };

        return new GoogleGeocodingService(
            httpClient,
            Options.Create(new GoogleGeocodingOptions { ApiKey = "test-key", Language = language }),
            NullLogger<GoogleGeocodingService>.Instance);
    }
}
