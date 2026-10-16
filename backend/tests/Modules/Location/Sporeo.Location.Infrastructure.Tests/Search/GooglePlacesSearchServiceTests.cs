using System.Net;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Sporeo.Location.Infrastructure.Configuration;
using Sporeo.Location.Infrastructure.Providers.GooglePlaces;

namespace Sporeo.Location.Infrastructure.Tests.Search;

public sealed class GooglePlacesSearchServiceTests
{
    internal const string AutocompleteResponse =
        """
        {
          "suggestions": [
            {
              "placePrediction": {
                "placeId": "ChIJ0RhONcBEFkcRv4pHdrW2a7Q",
                "text": { "text": "Kraków, Polska" },
                "structuredFormat": {
                  "mainText": { "text": "Kraków" },
                  "secondaryText": { "text": "Polska" }
                }
              }
            },
            { "queryPrediction": { "text": { "text": "kraków pizza" } } },
            {
              "placePrediction": {
                "placeId": "ChIJ-region",
                "text": { "text": "Krakow Township" }
              }
            }
          ]
        }
        """;

    internal const string PlaceResponse =
        """
        {
          "id": "ChIJ0RhONcBEFkcRv4pHdrW2a7Q",
          "formattedAddress": "Kraków, Polska",
          "location": { "latitude": 50.0646501, "longitude": 19.9449799 }
        }
        """;

    [Fact]
    public async Task AutocompleteAsync_ShouldPostSessionRegionsAndFieldMask()
    {
        var handler = CapturingHandler.Json(AutocompleteResponse);
        var sut = CreateSut(handler, includedRegionCodes: ["pl"]);

        var result = await sut.AutocompleteAsync("Krak", "token-1", null);

        result.IsSuccess.Should().BeTrue();
        var request = handler.Requests.Should().ContainSingle().Subject;
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be("https://places.googleapis.com/v1/places:autocomplete");
        request.Headers["X-Goog-FieldMask"].Should().Be(GooglePlacesSearchService.AutocompleteFieldMask);
        request.Headers.Should().NotContainKey("X-Goog-Api-Key");

        using var body = JsonDocument.Parse(request.Body!);
        body.RootElement.GetProperty("input").GetString().Should().Be("Krak");
        body.RootElement.GetProperty("sessionToken").GetString().Should().Be("token-1");
        body.RootElement.GetProperty("languageCode").GetString().Should().Be("en");
        body.RootElement.GetProperty("includedPrimaryTypes").EnumerateArray()
            .Select(type => type.GetString()).Should().Equal("(regions)");
        body.RootElement.GetProperty("includedRegionCodes").EnumerateArray()
            .Select(code => code.GetString()).Should().Equal("pl");
    }

    [Fact]
    public async Task AutocompleteAsync_WithoutRegionCodes_ShouldOmitThem()
    {
        var handler = CapturingHandler.Json(AutocompleteResponse);
        var sut = CreateSut(handler);

        await sut.AutocompleteAsync("Krak", "token-1", "en");

        using var body = JsonDocument.Parse(handler.Requests[0].Body!);
        body.RootElement.TryGetProperty("includedRegionCodes", out _).Should().BeFalse();
        body.RootElement.GetProperty("languageCode").GetString().Should().Be("en");
    }

    [Fact]
    public async Task AutocompleteAsync_ShouldMapPlacePredictionsOnly()
    {
        var sut = CreateSut(CapturingHandler.Json(AutocompleteResponse));

        var result = await sut.AutocompleteAsync("Krak", "token-1", null);

        result.Value.Should().HaveCount(2);
        result.Value[0].PlaceId.Should().Be("ChIJ0RhONcBEFkcRv4pHdrW2a7Q");
        result.Value[0].Text.Should().Be("Kraków, Polska");
        result.Value[0].MainText.Should().Be("Kraków");
        result.Value[0].SecondaryText.Should().Be("Polska");
        result.Value[1].MainText.Should().Be("Krakow Township");
        result.Value[1].SecondaryText.Should().BeNull();
    }

    [Fact]
    public async Task AutocompleteAsync_WithNoMatches_ShouldReturnEmptyList()
    {
        var sut = CreateSut(CapturingHandler.Json("{}"));

        var result = await sut.AutocompleteAsync("Xyzzy", "token-1", null);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();
    }

    [Fact]
    public async Task GetPlaceDetailsAsync_ShouldSendSessionTokenAndEssentialsFieldMask()
    {
        var handler = CapturingHandler.Json(PlaceResponse);
        var sut = CreateSut(handler);

        var result = await sut.GetPlaceDetailsAsync("ChIJ0RhONcBEFkcRv4pHdrW2a7Q", "token-1", "en");

        result.IsSuccess.Should().BeTrue();
        var request = handler.Requests.Should().ContainSingle().Subject;
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsolutePath.Should().Be("/v1/places/ChIJ0RhONcBEFkcRv4pHdrW2a7Q");
        request.Uri.Query.Should().Be("?sessionToken=token-1&languageCode=en");
        request.Headers["X-Goog-FieldMask"].Should().Be("id,formattedAddress,location");
    }

    [Fact]
    public async Task GetPlaceDetailsAsync_ShouldMapCoordinates()
    {
        var sut = CreateSut(CapturingHandler.Json(PlaceResponse));

        var result = await sut.GetPlaceDetailsAsync("ChIJ0RhONcBEFkcRv4pHdrW2a7Q", "token-1", null);

        result.Value.PlaceId.Should().Be("ChIJ0RhONcBEFkcRv4pHdrW2a7Q");
        result.Value.FormattedAddress.Should().Be("Kraków, Polska");
        result.Value.Coordinates.Latitude.Should().BeApproximately(50.06465, 0.00001);
        result.Value.Coordinates.Longitude.Should().BeApproximately(19.94498, 0.00001);
    }

    [Theory]
    [InlineData("""{ "id": "x", "formattedAddress": "Kraków" }""")]
    [InlineData("""{ "id": "x", "location": { "latitude": 120, "longitude": 19.9 } }""")]
    [InlineData("not json")]
    public async Task GetPlaceDetailsAsync_WithUnusablePayload_ShouldReturnParseError(string payload)
    {
        var sut = CreateSut(CapturingHandler.Json(payload));

        var result = await sut.GetPlaceDetailsAsync("x", "token-1", null);

        result.Error.Code.Should().Be("Search.ParseError");
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, "Search.PlaceNotFound")]
    [InlineData(HttpStatusCode.BadRequest, "Search.InvalidRequest")]
    [InlineData(HttpStatusCode.Unauthorized, "Search.ProviderRejected")]
    [InlineData(HttpStatusCode.Forbidden, "Search.ProviderRejected")]
    [InlineData(HttpStatusCode.TooManyRequests, "Search.RateLimited")]
    [InlineData(HttpStatusCode.InternalServerError, "Search.ProviderUnavailable")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "Search.ProviderUnavailable")]
    public async Task GetPlaceDetailsAsync_WithErrorStatus_ShouldMapToError(HttpStatusCode statusCode, string expectedCode)
    {
        var sut = CreateSut(CapturingHandler.Json(
            """{ "error": { "code": 400, "message": "Not a valid Place ID.", "status": "INVALID_ARGUMENT" } }""",
            statusCode));

        var result = await sut.GetPlaceDetailsAsync("x", "token-1", null);

        result.Error.Code.Should().Be(expectedCode);
    }

    [Fact]
    public async Task AutocompleteAsync_WithBadRequest_ShouldReturnProviderRejected()
    {
        var sut = CreateSut(CapturingHandler.Json(
            """{ "error": { "code": 400, "message": "Invalid region code.", "status": "INVALID_ARGUMENT" } }""",
            HttpStatusCode.BadRequest));

        var result = await sut.AutocompleteAsync("Krak", "token-1", null);

        result.Error.Code.Should().Be("Search.ProviderRejected");
    }

    [Fact]
    public async Task AutocompleteAsync_WhenConnectionFails_ShouldReturnProviderUnavailable()
    {
        var sut = CreateSut(new CapturingHandler(_ => throw new HttpRequestException("Connection refused")));

        var result = await sut.AutocompleteAsync("Krak", "token-1", null);

        result.Error.Code.Should().Be("Search.ProviderUnavailable");
    }

    [Fact]
    public async Task AutocompleteAsync_WhenCancelled_ShouldThrow()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var sut = CreateSut(CapturingHandler.Json(AutocompleteResponse));

        var act = () => sut.AutocompleteAsync("Krak", "token-1", null, cancellation.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    internal static GooglePlacesSearchService CreateSut(HttpMessageHandler handler, string[]? includedRegionCodes = null)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://places.googleapis.com/v1/")
        };

        return new GooglePlacesSearchService(
            httpClient,
            Options.Create(new GooglePlacesOptions
            {
                ApiKey = "test-key",
                IncludedRegionCodes = includedRegionCodes ?? []
            }),
            NullLogger<GooglePlacesSearchService>.Instance);
    }
}

internal sealed record CapturedRequest(
    HttpMethod Method,
    Uri Uri,
    IReadOnlyDictionary<string, string> Headers,
    string? Body);

internal sealed class CapturingHandler(Func<HttpRequestMessage, HttpResponseMessage> factory) : HttpMessageHandler
{
    public List<CapturedRequest> Requests { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        var headers = request.Headers.ToDictionary(header => header.Key, header => string.Join(",", header.Value));
        Requests.Add(new CapturedRequest(request.Method, request.RequestUri!, headers, body));

        return factory(request);
    }

    public static CapturingHandler Json(string json, HttpStatusCode statusCode = HttpStatusCode.OK) =>
        new(_ => new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });
}
