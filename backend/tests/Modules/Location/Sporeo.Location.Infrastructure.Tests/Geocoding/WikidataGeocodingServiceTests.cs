// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Sporeo.Location.Infrastructure.Configuration;
using Sporeo.Location.Infrastructure.Providers.Wikidata;
using Sporeo.Location.Infrastructure.Tests.Http;

namespace Sporeo.Location.Infrastructure.Tests.Geocoding;

public sealed class WikidataGeocodingServiceTests
{
    // api.php?action=query&list=search: one item hit, Q1234567, a stadium in Warsaw.
    public const string SearchFoundResponse =
        """
        {
          "batchcomplete": "",
          "query": {
            "search": [
              { "ns": 0, "title": "Q1234567", "pageid": 1234567 }
            ]
          }
        }
        """;

    // api.php?action=wbgetentities for Q1234567: a stadium (P31 Q483110) at 52.2395, 21.0458 (P625).
    public const string EntitiesFoundResponse =
        """
        {
          "entities": {
            "Q1234567": {
              "id": "Q1234567",
              "labels": { "en": { "language": "en", "value": "National Stadium" } },
              "descriptions": { "en": { "language": "en", "value": "stadium in Warsaw, Poland" } },
              "claims": {
                "P31": [
                  {
                    "mainsnak": {
                      "snaktype": "value",
                      "property": "P31",
                      "datavalue": {
                        "value": { "entity-type": "item", "numeric-id": 483110, "id": "Q483110" },
                        "type": "wikibase-entityid"
                      }
                    }
                  }
                ],
                "P625": [
                  {
                    "mainsnak": {
                      "snaktype": "value",
                      "property": "P625",
                      "datavalue": {
                        "value": { "latitude": 52.2395, "longitude": 21.0458, "altitude": null, "precision": 0.0001, "globe": "http://www.wikidata.org/entity/Q2" },
                        "type": "globecoordinate"
                      }
                    }
                  }
                ]
              }
            }
          }
        }
        """;

    public const string SearchEmptyResponse = """{"batchcomplete":"","query":{"search":[]}}""";

    [Fact]
    public async Task GetVenueLocationAsync_WhenVenueFound_ShouldMapCoordinatesWithoutAddress()
    {
        var handler = Found();
        var sut = CreateSut(handler);

        var result = await sut.GetVenueLocationAsync("The National Stadium", null, "Warsaw", "Poland");

        result.IsSuccess.Should().BeTrue();
        result.Value.Coordinates.Latitude.Should().BeApproximately(52.2395, 0.0001);
        result.Value.Coordinates.Longitude.Should().BeApproximately(21.0458, 0.0001);
        result.Value.Address.Should().BeNull();
        handler.Requests.Should().HaveCount(2);
        handler.Requests[0].Uri.AbsolutePath.Should().Be("/w/api.php");
        handler.Requests[0].Uri.Query.Should().Contain("list=search").And.Contain("srlimit=5");
        DecodedQuery(handler.Requests[0].Uri).Should().Contain("The National Stadium Warsaw haswbstatement:P625");
        handler.Requests[1].Uri.Query.Should().Contain("action=wbgetentities").And.Contain("ids=Q1234567");
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenCityQueryFindsNothing_ShouldRetryWithNameOnly()
    {
        var handler = new CapturingHandler(request => IsSearch(request)
            ? JsonResponse(request.RequestUri!.Query.Contains("Warsaw") ? SearchEmptyResponse : SearchFoundResponse)
            : JsonResponse(EntitiesFoundResponse));
        var sut = CreateSut(handler);

        var result = await sut.GetVenueLocationAsync("The National Stadium", null, "Warsaw", "Poland");

        result.IsSuccess.Should().BeTrue();
        result.Value.Coordinates.Latitude.Should().BeApproximately(52.2395, 0.0001);
        var searches = SearchUris(handler);
        searches.Should().HaveCount(2);
        DecodedQuery(searches[0]).Should().Contain("The National Stadium Warsaw haswbstatement:P625");
        DecodedQuery(searches[1]).Should().Contain("The National Stadium haswbstatement:P625")
            .And.NotContain("Warsaw");
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenCityIsMissing_ShouldSendOnlyNameQuery()
    {
        var handler = Found();
        var sut = CreateSut(handler);

        var result = await sut.GetVenueLocationAsync("The National Stadium", null, null, null);

        result.IsSuccess.Should().BeTrue();
        var searches = SearchUris(handler);
        searches.Should().ContainSingle();
        DecodedQuery(searches[0]).Should().Contain("The National Stadium haswbstatement:P625");
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenFirstCandidateIsNotVenue_ShouldPickNextVenue()
    {
        var sut = CreateSut(Routed(
            Search("Q100", "Q200"),
            Entities(
                Entity("Q100", "Warsaw", "capital city of Poland", "Q515", (52.2297, 21.0122)),
                Entity("Q200", "National Stadium", "stadium in Warsaw, Poland", "Q483110", (52.2395, 21.0458)))));

        var result = await sut.GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");

        result.IsSuccess.Should().BeTrue();
        result.Value.Coordinates.Latitude.Should().BeApproximately(52.2395, 0.0001);
        result.Value.Coordinates.Longitude.Should().BeApproximately(21.0458, 0.0001);
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenNoCandidateIsVenue_ShouldReturnNotFound()
    {
        var sut = CreateSut(Routed(
            Search("Q100"),
            Entities(Entity("Q100", "Warsaw", "capital city of Poland", "Q515", (52.2297, 21.0122)))));

        var result = await sut.GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Geocoding.NotFound");
    }

    [Theory]
    [InlineData("Municipal Stadium", "")]
    [InlineData("Central Complex", "multi-purpose arena in Poland")]
    public async Task GetVenueLocationAsync_WhenLabelOrDescriptionHasVenueKeyword_ShouldAcceptWithoutVenueType(
        string label,
        string description)
    {
        var sut = CreateSut(Routed(
            Search("Q300"),
            Entities(Entity("Q300", label, description, "Q515", (50.0647, 19.9450)))));

        var result = await sut.GetVenueLocationAsync("Municipal Stadium", null, "Krakow", "Poland");

        result.IsSuccess.Should().BeTrue();
        result.Value.Coordinates.Latitude.Should().BeApproximately(50.0647, 0.0001);
        result.Value.Coordinates.Longitude.Should().BeApproximately(19.9450, 0.0001);
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenKeywordIsInsideAWord_ShouldNotTreatItAsVenue()
    {
        var sut = CreateSut(Routed(
            Search("Q42448"),
            Entities(Entity("Q42448", "Sheffield", "city in South Yorkshire, England", "Q515", (53.3811, -1.4701)))));

        var result = await sut.GetVenueLocationAsync("Bramall Lane", null, "Sheffield", "England");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Geocoding.NotFound");
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenCandidateHasNoCoordinate_ShouldSkipIt()
    {
        var sut = CreateSut(Routed(
            Search("Q400", "Q500"),
            Entities(
                Entity("Q400", "National Stadium", "stadium in Warsaw, Poland", "Q483110"),
                Entity("Q500", "Municipal Stadium", "stadium in Krakow, Poland", "Q483110", (50.0647, 19.9450)))));

        var result = await sut.GetVenueLocationAsync("Stadium", null, "Krakow", "Poland");

        result.IsSuccess.Should().BeTrue();
        result.Value.Coordinates.Latitude.Should().BeApproximately(50.0647, 0.0001);
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenOnlyPolishLabelHasVenueKeyword_ShouldAcceptThroughPolishLabel()
    {
        var sut = CreateSut(Routed(
            Search("Q700"),
            Entities(Entity("Q700", "Stadion Miejski w Zambrowie", "", coordinate: (52.9889, 22.2430), language: "pl"))));

        var result = await sut.GetVenueLocationAsync("Stadion Miejski", null, "Zambrow", "Poland");

        result.IsSuccess.Should().BeTrue();
        result.Value.Coordinates.Latitude.Should().BeApproximately(52.9889, 0.0001);
        result.Value.Coordinates.Longitude.Should().BeApproximately(22.2430, 0.0001);
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenDefaultLanguages_ShouldRequestEnglishAndPolishLabels()
    {
        var handler = Found();
        var sut = CreateSut(handler);

        await sut.GetVenueLocationAsync("The National Stadium", null, "Warsaw", "Poland");

        handler.Requests[1].Uri.Query.Should().Contain("languages=en%7Cpl");
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenLanguagesConfigured_ShouldRequestOnlyConfiguredLanguages()
    {
        var handler = Found();
        var sut = CreateSut(handler, new WikidataOptions { Languages = ["en"] });

        await sut.GetVenueLocationAsync("The National Stadium", null, "Warsaw", "Poland");

        handler.Requests[1].Uri.Query.Should().Contain("languages=en&").And.NotContain("languages=en%7C");
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenVenueKeywordsConfigured_ShouldReplaceDefaultKeywords()
    {
        var sut = CreateSut(
            Routed(
                Search("Q800"),
                Entities(Entity("Q800", "Central Arena", "building in Poland", coordinate: (50.0647, 19.9450)))),
            new WikidataOptions { VenueKeywords = ["stadium"] });

        var result = await sut.GetVenueLocationAsync("Central Arena", null, "Krakow", "Poland");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Geocoding.NotFound");
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenSearchIsEmpty_ShouldReturnNotFoundWithoutEntityRequest()
    {
        var handler = CapturingHandler.Json(SearchEmptyResponse);
        var sut = CreateSut(handler);

        var result = await sut.GetVenueLocationAsync("Ghost Arena", null, "Nowhere", "Poland");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Geocoding.NotFound");
        handler.Requests.Should().HaveCount(2, "the name-only query follows the empty name and city query");
        handler.Requests.Should().OnlyContain(request => request.Uri.Query.Contains("list=search"));
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "Geocoding.RateLimited")]
    [InlineData(HttpStatusCode.Forbidden, "Geocoding.ProviderRejected")]
    [InlineData(HttpStatusCode.InternalServerError, "Geocoding.HttpError")]
    public async Task GetVenueLocationAsync_WithErrorStatus_ShouldReturnMatchingError(
        HttpStatusCode statusCode,
        string expectedErrorCode)
    {
        var sut = CreateSut(CapturingHandler.Status(statusCode));

        var result = await sut.GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(expectedErrorCode);
    }

    [Theory]
    [InlineData("""{"error":{"code":"ratelimited","info":"Too many requests."}}""", "Geocoding.RateLimited")]
    [InlineData("""{"error":{"code":"maxlag","info":"Waiting for replicas."}}""", "Geocoding.RateLimited")]
    [InlineData("""{"error":{"code":"internal_api_error_DBQueryError","info":"Database query error."}}""", "Geocoding.HttpError")]
    public async Task GetVenueLocationAsync_WhenBodyHasApiError_ShouldReturnMatchingError(
        string json,
        string expectedErrorCode)
    {
        var sut = CreateSut(CapturingHandler.Json(json));

        var result = await sut.GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(expectedErrorCode);
    }

    [Fact]
    public async Task GetVenueLocationAsync_WithMalformedJson_ShouldReturnParseError()
    {
        var sut = CreateSut(CapturingHandler.Json("not json"));

        var result = await sut.GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Geocoding.ParseError");
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenCoordinatesOutOfRange_ShouldReturnCoordinatesError()
    {
        var sut = CreateSut(Routed(
            Search("Q600"),
            Entities(Entity("Q600", "National Stadium", "stadium in Warsaw, Poland", "Q483110", (95.0, 21.0)))));

        var result = await sut.GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Coordinates.InvalidLatitude");
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenHandlerThrowsHttpRequestException_ShouldReturnUnexpectedFailure()
    {
        var sut = CreateSut(new CapturingHandler(_ => throw new HttpRequestException("Network is down.")));

        var result = await sut.GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Geocoding.Exception");
    }

    [Fact]
    public async Task GetVenueLocationAsync_WhenCanceled_ShouldPropagateCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var sut = CreateSut(Found());

        var act = () => sut.GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland", cancellation.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    /// <summary>
    /// A handler that answers the search with <see cref="SearchFoundResponse"/> and the entity lookup with
    /// <see cref="EntitiesFoundResponse"/>, routed by the request query.
    /// </summary>
    internal static CapturingHandler Found() => Routed(SearchFoundResponse, EntitiesFoundResponse);

    internal static CapturingHandler Routed(string searchJson, string entitiesJson) =>
        new(request => JsonResponse(IsSearch(request) ? searchJson : entitiesJson));

    internal static WikidataGeocodingService CreateSut(HttpMessageHandler handler, WikidataOptions? options = null)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://www.wikidata.org/w/")
        };
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Sporeo/1.0 (location-tests; contact@sporeo.app)");

        return new WikidataGeocodingService(
            httpClient,
            Options.Create(options ?? new WikidataOptions()),
            NullLogger<WikidataGeocodingService>.Instance);
    }

    private static bool IsSearch(HttpRequestMessage request) =>
        request.RequestUri!.Query.Contains("list=search", StringComparison.Ordinal);

    private static List<Uri> SearchUris(CapturingHandler handler) =>
        handler.Requests.Select(request => request.Uri).Where(uri => uri.Query.Contains("list=search")).ToList();

    private static string DecodedQuery(Uri uri) => Uri.UnescapeDataString(uri.Query);

    private static HttpResponseMessage JsonResponse(string json) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

    private static string Search(params string[] ids) =>
        new JsonObject
        {
            ["batchcomplete"] = "",
            ["query"] = new JsonObject
            {
                ["search"] = new JsonArray(ids.Select(id => (JsonNode)new JsonObject { ["ns"] = 0, ["title"] = id }).ToArray())
            }
        }.ToJsonString();

    private static string Entities(params (string Id, JsonNode Body)[] entities)
    {
        var map = new JsonObject();
        foreach (var (id, body) in entities)
            map[id] = body;

        return new JsonObject { ["entities"] = map }.ToJsonString();
    }

    private static (string Id, JsonNode Body) Entity(
        string id,
        string label,
        string description,
        string? instanceOf = null,
        (double Latitude, double Longitude)? coordinate = null,
        string language = "en")
    {
        var claims = new JsonObject();

        if (instanceOf is not null)
        {
            claims["P31"] = new JsonArray(Claim(
                "wikibase-entityid",
                new JsonObject { ["entity-type"] = "item", ["id"] = instanceOf }));
        }

        if (coordinate is { } point)
        {
            claims["P625"] = new JsonArray(Claim(
                "globecoordinate",
                new JsonObject
                {
                    ["latitude"] = point.Latitude,
                    ["longitude"] = point.Longitude,
                    ["altitude"] = null,
                    ["precision"] = 0.0001
                }));
        }

        return (id, new JsonObject
        {
            ["id"] = id,
            ["labels"] = new JsonObject { [language] = Term(label, language) },
            ["descriptions"] = new JsonObject { [language] = Term(description, language) },
            ["claims"] = claims
        });
    }

    private static JsonObject Claim(string valueType, JsonObject value) =>
        new()
        {
            ["mainsnak"] = new JsonObject
            {
                ["snaktype"] = "value",
                ["datavalue"] = new JsonObject { ["value"] = value, ["type"] = valueType }
            }
        };

    private static JsonObject Term(string value, string language = "en") => new() { ["language"] = language, ["value"] = value };
}
