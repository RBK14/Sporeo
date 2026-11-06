using FluentAssertions;
using Sporeo.ServiceDefaults.Telemetry;

namespace Sporeo.ServiceDefaults.Tests.Telemetry;

public sealed class SensitiveUrlRedactorTests
{
    [Fact]
    public void Redact_ShouldRedactTheSportsDbApiKeyAndNominatimQuery()
    {
        var sportsDbUrl = "https://www.thesportsdb.com/api/v1/json/super-secret-key/eventspastleague.php?id=4328";
        var nominatimUrl = "https://nominatim.openstreetmap.org/search?q=National%20Stadium%2C%20Warsaw&format=json";

        SensitiveUrlRedactor.Redact(sportsDbUrl).Should().Be(
            "https://www.thesportsdb.com/api/v1/json/REDACTED/eventspastleague.php?id=4328");
        SensitiveUrlRedactor.Redact(nominatimUrl).Should().Be(
            "https://nominatim.openstreetmap.org/search?q=REDACTED&format=json");
    }

    [Fact]
    public void Redact_ShouldRedactGoogleApiKeyAndAddressQuery()
    {
        var googleUrl = "https://maps.googleapis.com/maps/api/geocode/json?address=national%20stadium%2C%20warsaw&key=super-secret-key";

        SensitiveUrlRedactor.Redact(googleUrl).Should().Be(
            "https://maps.googleapis.com/maps/api/geocode/json?address=REDACTED&key=REDACTED");
    }

    [Fact]
    public void Redact_ShouldRedactLocationSearchInputAndSessionToken()
    {
        var autocompleteUrl = "https://localhost:7302/api/v1/locations/autocomplete?input=Krak&sessionToken=abc-123&languageCode=pl";
        var placesUrl = "https://places.googleapis.com/v1/places/ChIJ0RhONcBEFkcRv4pHdrW2a7Q?sessionToken=abc-123&languageCode=pl";

        SensitiveUrlRedactor.Redact(autocompleteUrl).Should().Be(
            "https://localhost:7302/api/v1/locations/autocomplete?input=REDACTED&sessionToken=REDACTED&languageCode=pl");
        SensitiveUrlRedactor.Redact(placesUrl).Should().Be(
            "https://places.googleapis.com/v1/places/ChIJ0RhONcBEFkcRv4pHdrW2a7Q?sessionToken=REDACTED&languageCode=pl");
    }

    [Fact]
    public void Redact_ShouldKeepParametersWithSimilarNames()
    {
        var url = "https://api.example.test/resource?apikey=abc&qq=1&id=1";

        SensitiveUrlRedactor.Redact(url).Should().Be(url);
    }
}
