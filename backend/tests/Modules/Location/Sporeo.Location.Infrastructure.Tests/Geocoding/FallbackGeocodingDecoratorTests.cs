using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Sporeo.BuildingBlocks.Application.Abstractions.Caching;
using Sporeo.Location.Core.Common;
using Sporeo.Location.Core.Geocoding.Model;
using Sporeo.Location.Infrastructure.Caching;
using Sporeo.Location.Infrastructure.Configuration;
using Sporeo.Location.Infrastructure.Providers;
using Sporeo.Location.Infrastructure.Tests.Http;
using CacheEntry = Sporeo.Location.Infrastructure.Caching.GeocodingCache.GeocodingCacheEntry;

namespace Sporeo.Location.Infrastructure.Tests.Geocoding;

public sealed class FallbackGeocodingDecoratorTests
{
    private const string ExpectedCacheKey = "location:venues:v2:national stadium, warsaw, poland";
    private const string NominatimFound =
        """[{"lat":"52.2297","lon":"21.0122","address":{"city":"Warsaw","country":"Poland"}}]""";
    private const string NominatimAreaOnly =
        """[{"lat":"52.2297","lon":"21.0122","class":"place","type":"city","addresstype":"city","address":{"city":"Warsaw","country":"Poland"}}]""";
    private const string GoogleAreaOnly =
        """{"status":"OK","results":[{"geometry":{"location":{"lat":51.919438,"lng":19.145136}},"address_components":[{"long_name":"Poland","types":["country","political"]}],"types":["country","political"]}]}""";
    private const string GoogleZeroResults = """{"status":"ZERO_RESULTS","results":[]}""";
    private const string GoogleRequestDenied =
        """{"status":"REQUEST_DENIED","error_message":"The provided API key is invalid.","results":[]}""";

    private readonly ICacheService _cacheService = Substitute.For<ICacheService>();

    [Fact]
    public async Task GetVenueLocationAsync_WhenNominatimFinds_ShouldCacheItAndSkipGoogle()
    {
        var nominatim = CapturingHandler.Json(NominatimFound);
        var google = CapturingHandler.Json(GoogleGeocodingServiceTests.FoundResponse);
        var sut = CreateSut(nominatim, google);

        var result = await GeocodeAsync(sut);

        result.IsSuccess.Should().BeTrue();
        result.Value.Coordinates.Latitude.Should().BeApproximately(52.2297, 0.0001);
        google.Requests.Count.Should().Be(0);
        await _cacheService.Received(1).SetAsync(
            ExpectedCacheKey,
            Arg.Is<CacheEntry>(entry => entry.IsFound && entry.Provider == FallbackGeocodingDecorator.NominatimProvider),
            TimeSpan.FromDays(90),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("[]", HttpStatusCode.OK)]
    [InlineData("", HttpStatusCode.InternalServerError)]
    [InlineData("""[{"lat":"north","lon":"21.0"}]""", HttpStatusCode.OK)]
    public async Task GetVenueLocationAsync_WhenNominatimFails_ShouldFallBackToGoogleAndCacheUnderSameKey(
        string nominatimJson,
        HttpStatusCode nominatimStatus)
    {
        var nominatim = CapturingHandler.Json(nominatimJson, nominatimStatus);
        var google = CapturingHandler.Json(GoogleGeocodingServiceTests.FoundResponse);
        var sut = CreateSut(nominatim, google);

        var result = await GeocodeAsync(sut);

        result.IsSuccess.Should().BeTrue();
        result.Value.Coordinates.Latitude.Should().BeApproximately(52.2395, 0.0001);
        nominatim.Requests.Count.Should().Be(1);
        google.Requests.Count.Should().Be(1);
        await _cacheService.Received(1).SetAsync(
            ExpectedCacheKey,
            Arg.Is<CacheEntry>(entry => entry.IsFound && entry.Provider == FallbackGeocodingDecorator.GoogleProvider),
            TimeSpan.FromDays(90),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenNominatimIsRateLimited_ShouldReturnRateLimitedWithoutGoogle()
    {
        var google = CapturingHandler.Json(GoogleGeocodingServiceTests.FoundResponse);
        var sut = CreateSut(CapturingHandler.Status(HttpStatusCode.TooManyRequests), google);

        var result = await GeocodeAsync(sut);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Geocoding.RateLimited");
        google.Requests.Count.Should().Be(0);
        await _cacheService.DidNotReceiveWithAnyArgs().SetAsync<CacheEntry>(default!, default!, default, default);
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenBothReportNotFound_ShouldCacheMissAndReturnNotFound()
    {
        var sut = CreateSut(CapturingHandler.Json("[]"), CapturingHandler.Json(GoogleZeroResults));

        var result = await GeocodeAsync(sut);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Geocoding.NotFound");
        await _cacheService.Received(1).SetAsync(
            ExpectedCacheKey,
            Arg.Is<CacheEntry>(entry => !entry.IsFound),
            TimeSpan.FromDays(30),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenNominatimErrsAndGoogleReportsNotFound_ShouldReturnNotFoundWithoutCachingMiss()
    {
        var sut = CreateSut(
            CapturingHandler.Status(HttpStatusCode.BadGateway),
            CapturingHandler.Json(GoogleZeroResults));

        var result = await GeocodeAsync(sut);

        result.Error.Code.Should().Be("Geocoding.NotFound");
        await _cacheService.DidNotReceiveWithAnyArgs().SetAsync<CacheEntry>(default!, default!, default, default);
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenBothErr_ShouldReturnGoogleErrorWithoutCaching()
    {
        var sut = CreateSut(
            CapturingHandler.Status(HttpStatusCode.InternalServerError),
            CapturingHandler.Status(HttpStatusCode.ServiceUnavailable));

        var result = await GeocodeAsync(sut);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Geocoding.HttpError");
        await _cacheService.DidNotReceiveWithAnyArgs().SetAsync<CacheEntry>(default!, default!, default, default);
    }

    [Theory]
    [InlineData("[]", HttpStatusCode.OK, "Geocoding.NotFound")]
    [InlineData("", HttpStatusCode.InternalServerError, "Geocoding.HttpError")]
    public async Task GetVenueLocationAsync_WhenGoogleRejectsRequest_ShouldReturnNominatimOutcomeWithoutCaching(
        string nominatimJson,
        HttpStatusCode nominatimStatus,
        string expectedErrorCode)
    {
        var google = CapturingHandler.Json(GoogleRequestDenied);
        var sut = CreateSut(CapturingHandler.Json(nominatimJson, nominatimStatus), google);

        var result = await GeocodeAsync(sut);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(expectedErrorCode);
        google.Requests.Count.Should().Be(1);
        await _cacheService.DidNotReceiveWithAnyArgs().SetAsync<CacheEntry>(default!, default!, default, default);
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenNominatimImpreciseAndGoogleNotFound_ShouldCacheMissAndReturnImprecise()
    {
        var sut = CreateSut(CapturingHandler.Json(NominatimAreaOnly), CapturingHandler.Json(GoogleZeroResults));

        var result = await GeocodeAsync(sut);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Geocoding.Imprecise");
        await _cacheService.Received(1).SetAsync(
            ExpectedCacheKey,
            Arg.Is<CacheEntry>(entry => !entry.IsFound),
            TimeSpan.FromDays(30),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenNominatimNotFoundAndGoogleImprecise_ShouldCacheMiss()
    {
        var sut = CreateSut(CapturingHandler.Json("[]"), CapturingHandler.Json(GoogleAreaOnly));

        var result = await GeocodeAsync(sut);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Geocoding.Imprecise");
        await _cacheService.Received(1).SetAsync(
            ExpectedCacheKey,
            Arg.Is<CacheEntry>(entry => !entry.IsFound),
            TimeSpan.FromDays(30),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenNominatimImpreciseAndGoogleFinds_ShouldReturnGoogleAndCacheAsFound()
    {
        var google = CapturingHandler.Json(GoogleGeocodingServiceTests.FoundResponse);
        var sut = CreateSut(CapturingHandler.Json(NominatimAreaOnly), google);

        var result = await GeocodeAsync(sut);

        result.IsSuccess.Should().BeTrue();
        result.Value.Coordinates.Latitude.Should().BeApproximately(52.2395, 0.0001);
        google.Requests.Count.Should().Be(1);
        await _cacheService.Received(1).SetAsync(
            ExpectedCacheKey,
            Arg.Is<CacheEntry>(entry => entry.IsFound && entry.Provider == FallbackGeocodingDecorator.GoogleProvider),
            TimeSpan.FromDays(90),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenNominatimImpreciseAndGoogleRejected_ShouldReturnImpreciseWithoutCaching()
    {
        var sut = CreateSut(CapturingHandler.Json(NominatimAreaOnly), CapturingHandler.Json(GoogleRequestDenied));

        var result = await GeocodeAsync(sut);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Geocoding.Imprecise");
        await _cacheService.DidNotReceiveWithAnyArgs().SetAsync<CacheEntry>(default!, default!, default, default);
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenCacheHit_ShouldSkipBothProviders()
    {
        var coordinates = Coordinates.Create(52.2, 21.0).Value;
        _cacheService.GetAsync<CacheEntry>(ExpectedCacheKey, Arg.Any<CancellationToken>())
            .Returns(CacheEntry.Found(new GeocodedLocation(coordinates, null), FallbackGeocodingDecorator.GoogleProvider));
        var nominatim = CapturingHandler.Json(NominatimFound);
        var google = CapturingHandler.Json(GoogleGeocodingServiceTests.FoundResponse);
        var sut = CreateSut(nominatim, google);

        var result = await GeocodeAsync(sut, ignoreCachedMiss: true);

        result.IsSuccess.Should().BeTrue();
        result.Value.Coordinates.Should().Be(coordinates);
        nominatim.Requests.Count.Should().Be(0);
        google.Requests.Count.Should().Be(0);
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenCachedMiss_ShouldReturnNotFoundWithoutProviders()
    {
        _cacheService.GetAsync<CacheEntry>(ExpectedCacheKey, Arg.Any<CancellationToken>())
            .Returns(CacheEntry.Miss());
        var nominatim = CapturingHandler.Json(NominatimFound);
        var sut = CreateSut(nominatim, CapturingHandler.Json(GoogleZeroResults));

        var result = await GeocodeAsync(sut);

        result.Error.Code.Should().Be("Geocoding.NotFound");
        nominatim.Requests.Count.Should().Be(0);
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenCachedMissIsIgnored_ShouldQueryProvidersAndReplaceMiss()
    {
        _cacheService.GetAsync<CacheEntry>(ExpectedCacheKey, Arg.Any<CancellationToken>())
            .Returns(CacheEntry.Miss());
        var google = CapturingHandler.Json(GoogleGeocodingServiceTests.FoundResponse);
        var sut = CreateSut(CapturingHandler.Json("[]"), google);

        var result = await GeocodeAsync(sut, ignoreCachedMiss: true);

        result.IsSuccess.Should().BeTrue();
        google.Requests.Count.Should().Be(1);
        await _cacheService.Received(1).SetAsync(
            ExpectedCacheKey,
            Arg.Is<CacheEntry>(entry => entry.IsFound),
            Arg.Any<TimeSpan?>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenCacheWriteFails_ShouldStillReturnProviderResult()
    {
        _cacheService.SetAsync(Arg.Any<string>(), Arg.Any<CacheEntry>(), Arg.Any<TimeSpan?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Redis is down."));
        var sut = CreateSut(CapturingHandler.Json("[]"), CapturingHandler.Json(GoogleGeocodingServiceTests.FoundResponse));

        var result = await GeocodeAsync(sut);

        result.IsSuccess.Should().BeTrue();
    }

    private static Task<BuildingBlocks.Domain.Results.Result<GeocodedLocation>> GeocodeAsync(
        FallbackGeocodingDecorator sut,
        bool ignoreCachedMiss = false) =>
        sut.GetVenueLocationAsync("The National Stadium", null, "Warsaw", "Poland", ignoreCachedMiss);

    private FallbackGeocodingDecorator CreateSut(HttpMessageHandler nominatimHandler, HttpMessageHandler googleHandler) =>
        new(
            NominatimGeocodingServiceTests.CreateSut(nominatimHandler),
            GoogleGeocodingServiceTests.CreateSut(googleHandler),
            new GeocodingCache(_cacheService),
            NullLogger<FallbackGeocodingDecorator>.Instance);
}
