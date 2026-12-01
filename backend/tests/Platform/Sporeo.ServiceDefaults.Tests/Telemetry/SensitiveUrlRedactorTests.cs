// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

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
    public void Redact_ShouldRedactWikidataSearchQueryAndKeepActionAndList()
    {
        var wikidataUrl = "https://www.wikidata.org/w/api.php?action=query&list=search&srsearch=National%20Stadium%20Warsaw%20haswbstatement%3AP625&srlimit=5&format=json";

        SensitiveUrlRedactor.Redact(wikidataUrl).Should().Be(
            "https://www.wikidata.org/w/api.php?action=query&list=search&srsearch=REDACTED&srlimit=5&format=json");
    }

    [Fact]
    public void Redact_ShouldRedactApiKeyQueryParameter()
    {
        var url = "https://api.example.test/geocode?q=stadium&key=super-secret-key&format=json";

        SensitiveUrlRedactor.Redact(url).Should().Be(
            "https://api.example.test/geocode?q=REDACTED&key=REDACTED&format=json");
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
