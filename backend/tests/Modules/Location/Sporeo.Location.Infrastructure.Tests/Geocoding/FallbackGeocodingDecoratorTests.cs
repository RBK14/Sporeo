// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Sporeo.BuildingBlocks.Application.Abstractions.Caching;
using Sporeo.Location.Core.Common;
using Sporeo.Location.Core.Geocoding.Model;
using Sporeo.Location.Infrastructure.Caching;
using Sporeo.Location.Infrastructure.Providers;
using Sporeo.Location.Infrastructure.Tests.Http;
using CacheEntry = Sporeo.Location.Infrastructure.Caching.GeocodingCache.GeocodingCacheEntry;

namespace Sporeo.Location.Infrastructure.Tests.Geocoding;

public sealed class FallbackGeocodingDecoratorTests
{
    private const string ExpectedCacheKey = "location:venues:v3:national stadium, warsaw, poland";
    private const string NominatimFound =
        """[{"lat":"52.2297","lon":"21.0122","address":{"city":"Warsaw","country":"Poland"}}]""";
    private const string NominatimAreaOnly =
        """[{"lat":"52.2297","lon":"21.0122","class":"place","type":"city","addresstype":"city","address":{"city":"Warsaw","country":"Poland"}}]""";

    private readonly ICacheService _cacheService = Substitute.For<ICacheService>();

    [Fact]
    public async Task GetVenueLocationAsync_WhenNominatimFinds_ShouldCacheItAndSkipWikidata()
    {
        var nominatim = CapturingHandler.Json(NominatimFound);
        var wikidata = WikidataGeocodingServiceTests.Found();
        var sut = CreateSut(nominatim, wikidata);

        var result = await GeocodeAsync(sut);

        result.IsSuccess.Should().BeTrue();
        result.Value.Coordinates.Latitude.Should().BeApproximately(52.2297, 0.0001);
        wikidata.Requests.Should().BeEmpty();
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
    public async Task GetVenueLocationAsync_WhenNominatimFails_ShouldFallBackToWikidataAndCacheUnderSameKey(
        string nominatimJson,
        HttpStatusCode nominatimStatus)
    {
        var nominatim = CapturingHandler.Json(nominatimJson, nominatimStatus);
        var wikidata = WikidataGeocodingServiceTests.Found();
        var sut = CreateSut(nominatim, wikidata);

        var result = await GeocodeAsync(sut);

        result.IsSuccess.Should().BeTrue();
        result.Value.Coordinates.Latitude.Should().BeApproximately(52.2395, 0.0001);
        result.Value.Address.Should().BeNull();
        nominatim.Requests.Count.Should().Be(1);
        wikidata.Requests.Count.Should().Be(2);
        await _cacheService.Received(1).SetAsync(
            ExpectedCacheKey,
            Arg.Is<CacheEntry>(entry => entry.IsFound && entry.Provider == FallbackGeocodingDecorator.WikidataProvider),
            TimeSpan.FromDays(90),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenNominatimIsRateLimited_ShouldReturnRateLimitedWithoutWikidata()
    {
        var wikidata = WikidataGeocodingServiceTests.Found();
        var sut = CreateSut(CapturingHandler.Status(HttpStatusCode.TooManyRequests), wikidata);

        var result = await GeocodeAsync(sut);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Geocoding.RateLimited");
        wikidata.Requests.Should().BeEmpty();
        await _cacheService.DidNotReceiveWithAnyArgs().SetAsync<CacheEntry>(default!, default!, default, default);
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenBothReportNotFound_ShouldCacheMissAndReturnNotFound()
    {
        var sut = CreateSut(
            CapturingHandler.Json("[]"),
            CapturingHandler.Json(WikidataGeocodingServiceTests.SearchEmptyResponse));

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
    public async Task GetVenueLocationAsync_WhenNominatimErrsAndWikidataReportsNotFound_ShouldReturnNotFoundWithoutCachingMiss()
    {
        var sut = CreateSut(
            CapturingHandler.Status(HttpStatusCode.BadGateway),
            CapturingHandler.Json(WikidataGeocodingServiceTests.SearchEmptyResponse));

        var result = await GeocodeAsync(sut);

        result.Error.Code.Should().Be("Geocoding.NotFound");
        await _cacheService.DidNotReceiveWithAnyArgs().SetAsync<CacheEntry>(default!, default!, default, default);
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenBothErr_ShouldReturnWikidataErrorWithoutCaching()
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
    public async Task GetVenueLocationAsync_WhenWikidataRejectsRequest_ShouldReturnNominatimOutcomeWithoutCaching(
        string nominatimJson,
        HttpStatusCode nominatimStatus,
        string expectedErrorCode)
    {
        var wikidata = CapturingHandler.Status(HttpStatusCode.Forbidden);
        var sut = CreateSut(CapturingHandler.Json(nominatimJson, nominatimStatus), wikidata);

        var result = await GeocodeAsync(sut);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(expectedErrorCode);
        wikidata.Requests.Count.Should().Be(1);
        await _cacheService.DidNotReceiveWithAnyArgs().SetAsync<CacheEntry>(default!, default!, default, default);
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenNominatimImpreciseAndWikidataNotFound_ShouldCacheMissAndReturnImprecise()
    {
        var sut = CreateSut(
            CapturingHandler.Json(NominatimAreaOnly),
            CapturingHandler.Json(WikidataGeocodingServiceTests.SearchEmptyResponse));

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
    public async Task GetVenueLocationAsync_WhenNominatimNotFoundAndWikidataErrs_ShouldReturnWikidataErrorWithoutCaching()
    {
        var sut = CreateSut(
            CapturingHandler.Json("[]"),
            CapturingHandler.Status(HttpStatusCode.ServiceUnavailable));

        var result = await GeocodeAsync(sut);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Geocoding.HttpError");
        await _cacheService.DidNotReceiveWithAnyArgs().SetAsync<CacheEntry>(default!, default!, default, default);
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenNominatimImpreciseAndWikidataFinds_ShouldReturnWikidataAndCacheAsFound()
    {
        var wikidata = WikidataGeocodingServiceTests.Found();
        var sut = CreateSut(CapturingHandler.Json(NominatimAreaOnly), wikidata);

        var result = await GeocodeAsync(sut);

        result.IsSuccess.Should().BeTrue();
        result.Value.Coordinates.Latitude.Should().BeApproximately(52.2395, 0.0001);
        wikidata.Requests.Count.Should().Be(2);
        await _cacheService.Received(1).SetAsync(
            ExpectedCacheKey,
            Arg.Is<CacheEntry>(entry => entry.IsFound && entry.Provider == FallbackGeocodingDecorator.WikidataProvider),
            TimeSpan.FromDays(90),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenNominatimImpreciseAndWikidataRejected_ShouldReturnImpreciseWithoutCaching()
    {
        var sut = CreateSut(CapturingHandler.Json(NominatimAreaOnly), CapturingHandler.Status(HttpStatusCode.Forbidden));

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
            .Returns(CacheEntry.Found(new GeocodedLocation(coordinates, null), FallbackGeocodingDecorator.WikidataProvider));
        var nominatim = CapturingHandler.Json(NominatimFound);
        var wikidata = WikidataGeocodingServiceTests.Found();
        var sut = CreateSut(nominatim, wikidata);

        var result = await GeocodeAsync(sut, ignoreCachedMiss: true);

        result.IsSuccess.Should().BeTrue();
        result.Value.Coordinates.Should().Be(coordinates);
        nominatim.Requests.Count.Should().Be(0);
        wikidata.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenCachedMiss_ShouldReturnNotFoundWithoutProviders()
    {
        _cacheService.GetAsync<CacheEntry>(ExpectedCacheKey, Arg.Any<CancellationToken>())
            .Returns(CacheEntry.Miss());
        var nominatim = CapturingHandler.Json(NominatimFound);
        var sut = CreateSut(nominatim, WikidataGeocodingServiceTests.Found());

        var result = await GeocodeAsync(sut);

        result.Error.Code.Should().Be("Geocoding.NotFound");
        nominatim.Requests.Count.Should().Be(0);
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenCachedMissIsIgnored_ShouldQueryProvidersAndReplaceMiss()
    {
        _cacheService.GetAsync<CacheEntry>(ExpectedCacheKey, Arg.Any<CancellationToken>())
            .Returns(CacheEntry.Miss());
        var wikidata = WikidataGeocodingServiceTests.Found();
        var sut = CreateSut(CapturingHandler.Json("[]"), wikidata);

        var result = await GeocodeAsync(sut, ignoreCachedMiss: true);

        result.IsSuccess.Should().BeTrue();
        wikidata.Requests.Count.Should().Be(2);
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
        var sut = CreateSut(CapturingHandler.Json("[]"), WikidataGeocodingServiceTests.Found());

        var result = await GeocodeAsync(sut);

        result.IsSuccess.Should().BeTrue();
    }

    private static Task<BuildingBlocks.Domain.Results.Result<GeocodedLocation>> GeocodeAsync(
        FallbackGeocodingDecorator sut,
        bool ignoreCachedMiss = false) =>
        sut.GetVenueLocationAsync("The National Stadium", null, "Warsaw", "Poland", ignoreCachedMiss);

    private FallbackGeocodingDecorator CreateSut(HttpMessageHandler nominatimHandler, HttpMessageHandler wikidataHandler) =>
        new(
            NominatimGeocodingServiceTests.CreateSut(nominatimHandler),
            WikidataGeocodingServiceTests.CreateSut(wikidataHandler),
            new GeocodingCache(_cacheService),
            NullLogger<FallbackGeocodingDecorator>.Instance);
}
