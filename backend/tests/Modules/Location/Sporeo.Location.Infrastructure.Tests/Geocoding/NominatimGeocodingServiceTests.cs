using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Sporeo.Location.Infrastructure.Providers.Nominatim;

namespace Sporeo.Location.Infrastructure.Tests.Geocoding;

public sealed class NominatimGeocodingServiceTests
{
    [Fact]
    public async Task GetVenueLocationAsync_WhenFound_ShouldParseResultAndQueryNormalizedAddress()
    {
        var handler = RecordingHandler.Json(
            """[{"lat":"52.2297","lon":"21.0122","address":{"road":"Main","city":"Warsaw","country":"Poland"}}]""");
        var sut = CreateSut(handler);

        var result = await sut.GetVenueLocationAsync("The National  Stadium", "Main", "Warsaw", "Poland");

        result.IsSuccess.Should().BeTrue();
        result.Value.Coordinates.Latitude.Should().BeApproximately(52.2297, 0.0001);
        result.Value.Address!.Street.Should().Be("Main");
        result.Value.Address.City.Should().Be("Warsaw");
        handler.CallCount.Should().Be(1);
        handler.RequestUris[0].Query.Should().Contain("q=national%20stadium%2C%20main%2C%20warsaw%2C%20poland");
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenEmptyResults_ShouldReturnNotFound()
    {
        var sut = CreateSut(RecordingHandler.Json("[]"));

        var result = await sut.GetVenueLocationAsync("Ghost Arena", null, "Nowhere", "Poland");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Geocoding.NotFound");
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "Geocoding.RateLimited")]
    [InlineData(HttpStatusCode.InternalServerError, "Geocoding.HttpError")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "Geocoding.HttpError")]
    public async Task GetVenueLocationAsync_WithErrorStatus_ShouldReturnMatchingError(
        HttpStatusCode statusCode,
        string expectedErrorCode)
    {
        var sut = CreateSut(RecordingHandler.Status(statusCode));

        var result = await sut.GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(expectedErrorCode);
    }

    [Fact]
    public async Task GetVenueLocationAsync_WithUnparsableCoordinates_ShouldReturnParseError()
    {
        var sut = CreateSut(
            RecordingHandler.Json("""[{"lat":"north","lon":"21.0122"}]"""));

        var result = await sut.GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Geocoding.ParseError");
    }

    internal static NominatimGeocodingService CreateSut(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://nominatim.openstreetmap.org/")
        };
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Sporeo/1.0 (location-tests; contact@sporeo.app)");

        return new NominatimGeocodingService(
            httpClient,
            NullLogger<NominatimGeocodingService>.Instance);
    }
}
