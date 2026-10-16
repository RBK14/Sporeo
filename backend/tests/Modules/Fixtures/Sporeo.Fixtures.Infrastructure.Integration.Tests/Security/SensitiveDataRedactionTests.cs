using FluentAssertions;
using Sporeo.BuildingBlocks.Infrastructure.Http;
using Sporeo.ServiceDefaults.Telemetry;

namespace Sporeo.Fixtures.Infrastructure.Integration.Tests.Security;

public sealed class SensitiveDataRedactionTests
{
    [Fact]
    public void SensitiveUrlRedactor_RedactsTheSportsDbApiKeyAndNominatimQuery()
    {
        var sportsDbUrl = "https://www.thesportsdb.com/api/v1/json/super-secret-key/eventspastleague.php?id=4328";
        var nominatimUrl = "https://nominatim.openstreetmap.org/search?q=National%20Stadium%2C%20Warsaw&format=json";

        SensitiveUrlRedactor.Redact(sportsDbUrl).Should().Be(
            "https://www.thesportsdb.com/api/v1/json/REDACTED/eventspastleague.php?id=4328");
        SensitiveUrlRedactor.Redact(nominatimUrl).Should().Be(
            "https://nominatim.openstreetmap.org/search?q=REDACTED&format=json");
    }

    [Fact]
    public void SensitiveUrlRedactor_RedactsGoogleApiKeyAndAddressQuery()
    {
        var googleUrl = "https://maps.googleapis.com/maps/api/geocode/json?address=national%20stadium%2C%20warsaw&key=super-secret-key";

        SensitiveUrlRedactor.Redact(googleUrl).Should().Be(
            "https://maps.googleapis.com/maps/api/geocode/json?address=REDACTED&key=REDACTED");
    }

    [Fact]
    public void SensitiveUrlRedactor_RedactsLocationSearchInputAndSessionToken()
    {
        var autocompleteUrl = "https://localhost:7302/api/v1/locations/autocomplete?input=Krak&sessionToken=abc-123&languageCode=pl";
        var placesUrl = "https://places.googleapis.com/v1/places/ChIJ0RhONcBEFkcRv4pHdrW2a7Q?sessionToken=abc-123&languageCode=pl";

        SensitiveUrlRedactor.Redact(autocompleteUrl).Should().Be(
            "https://localhost:7302/api/v1/locations/autocomplete?input=REDACTED&sessionToken=REDACTED&languageCode=pl");
        SensitiveUrlRedactor.Redact(placesUrl).Should().Be(
            "https://places.googleapis.com/v1/places/ChIJ0RhONcBEFkcRv4pHdrW2a7Q?sessionToken=REDACTED&languageCode=pl");
    }

    [Fact]
    public void SensitiveUrlRedactor_KeepsParametersWithSimilarNames()
    {
        var url = "https://api.example.test/resource?apikey=abc&qq=1&id=1";

        SensitiveUrlRedactor.Redact(url).Should().Be(url);
    }

    [Fact]
    public async Task ApiKeyHandler_WithPathPlaceholder_ReplacesTheSportsDbApiKeyPlaceholderInPath()
    {
        HttpRequestMessage? captured = null;
        var inner = new CaptureHandler(request =>
        {
            captured = request;
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK);
        });

        var handler = new ApiKeyHandler(() => "super-secret-key", ApiKeyPlacement.PathPlaceholder(), "TheSportsDB")
        {
            InnerHandler = inner
        };

        using var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://www.thesportsdb.com/api/v1/json/[API_KEY]/")
        };

        await client.GetAsync("eventspastleague.php?id=4328");

        captured.Should().NotBeNull();
        captured!.RequestUri!.ToString().Should().Contain("super-secret-key/");
        captured.RequestUri.ToString().Should().NotContain("[API_KEY]");
        client.BaseAddress!.AbsoluteUri.Should().Contain("[API_KEY]");
        client.BaseAddress.AbsoluteUri.Should().NotContain("super-secret-key");
    }

    private sealed class CaptureHandler(Func<HttpRequestMessage, HttpResponseMessage> factory) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(factory(request));
    }
}
