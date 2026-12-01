// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.Json.Nodes;

namespace Sporeo.E2E.Tests.Clients;

/// <summary>
/// The answers of the geocoding providers for one venue, matched by a text unique to the venue (its name).
/// </summary>
/// <remarks>
/// location-api asks Nominatim first (<c>/nominatim/search?q=name, [street,] [city,] country</c>) and Wikidata only when
/// Nominatim has no usable answer. Wikidata takes up to two searches (<c>/wikidata/w/api.php?action=query&amp;list=search
/// &amp;srsearch=name city haswbstatement:P625</c>, then the name alone) and one <c>action=wbgetentities</c> lookup of the
/// items found. Without an answer of the test, the recorded fallbacks apply: Nominatim finds nothing and Wikidata
/// answers an empty search.
/// </remarks>
public sealed class GeocodingStubs(ProviderStubs stubs, string venueName)
{
    /// <summary>The Nominatim searches for the venue.</summary>
    public JsonObject NominatimSearch => ProviderStubs.Get("/nominatim/search", ("q", ProviderStubs.Containing(venueName)));

    /// <summary>
    /// The Wikidata searches for the venue: <c>action=query</c> whose <c>srsearch</c> contains the venue name (with or
    /// without the city). WireMock matches the decoded value, so the escaping of spaces and of the <c>haswbstatement</c>
    /// colon does not matter. The entity lookups are not included.
    /// </summary>
    public JsonObject WikidataSearch => ProviderStubs.Get(
        "/wikidata/w/api.php",
        ("action", ProviderStubs.EqualTo("query")),
        ("srsearch", ProviderStubs.Containing(venueName)));

    /// <summary>
    /// Nominatim finds the venue as a stadium at the coordinates, in the shape of its recorded answers.
    /// </summary>
    public Task<Guid> NominatimFindsAsync(double latitude, double longitude, string city, TimeSpan? delay = null)
    {
        var lat = latitude.ToString(CultureInfo.InvariantCulture);
        var lon = longitude.ToString(CultureInfo.InvariantCulture);

        var place = new JsonObject
        {
            ["place_id"] = 1,
            ["licence"] = "Data © OpenStreetMap contributors, ODbL 1.0. http://osm.org/copyright",
            ["osm_type"] = "way",
            ["osm_id"] = 1,
            ["lat"] = lat,
            ["lon"] = lon,
            ["class"] = "leisure",
            ["type"] = "stadium",
            ["place_rank"] = 30,
            ["importance"] = 0.4,
            ["addresstype"] = "leisure",
            ["name"] = venueName,
            ["display_name"] = $"{venueName}, 1, Testowa, {city}, Poland",
            ["address"] = new JsonObject
            {
                ["leisure"] = venueName,
                ["house_number"] = "1",
                ["road"] = "Testowa",
                ["city"] = city,
                ["country"] = "Poland",
                ["country_code"] = "pl"
            },
            ["boundingbox"] = new JsonArray(lat, lat, lon, lon)
        };

        return stubs.RespondAsync(NominatimSearch, new JsonArray(place), delay);
    }

    /// <summary>
    /// Wikidata finds the venue: the search answers one item, and the lookup of that item answers a stadium
    /// (instance of <c>Q483110</c>) at the coordinates, labelled with the venue name, in the shape of the
    /// <c>wbgetentities</c> answer. Wikidata gives coordinates only, never an address.
    /// </summary>
    public async Task<Guid> WikidataFindsAsync(double latitude, double longitude)
    {
        // Unique per call, so that the lookup of this venue's item is told apart from other venues'.
        var itemId = $"Q{Random.Shared.Next(100_000_000, 999_999_999)}";

        var search = new JsonObject
        {
            ["batchcomplete"] = "",
            ["query"] = new JsonObject
            {
                ["searchinfo"] = new JsonObject { ["totalhits"] = 1 },
                ["search"] = new JsonArray(new JsonObject
                {
                    ["ns"] = 0,
                    ["title"] = itemId,
                    ["pageid"] = 1,
                    ["size"] = 1000,
                    ["wordcount"] = 100,
                    ["snippet"] = "",
                    ["timestamp"] = "2026-01-01T00:00:00Z"
                })
            }
        };

        var entities = new JsonObject
        {
            ["entities"] = new JsonObject
            {
                [itemId] = new JsonObject
                {
                    ["type"] = "item",
                    ["id"] = itemId,
                    ["labels"] = new JsonObject
                    {
                        ["en"] = new JsonObject { ["language"] = "en", ["value"] = venueName }
                    },
                    ["descriptions"] = new JsonObject
                    {
                        ["en"] = new JsonObject { ["language"] = "en", ["value"] = "stadium in Poland" }
                    },
                    ["claims"] = new JsonObject
                    {
                        ["P31"] = new JsonArray(Claim("wikibase-item", "wikibase-entityid", new JsonObject
                        {
                            ["entity-type"] = "item",
                            ["numeric-id"] = 483110,
                            ["id"] = "Q483110"
                        })),
                        ["P625"] = new JsonArray(Claim("globe-coordinate", "globecoordinate", new JsonObject
                        {
                            ["latitude"] = latitude,
                            ["longitude"] = longitude,
                            ["altitude"] = null,
                            ["precision"] = 0.0001,
                            ["globe"] = "http://www.wikidata.org/entity/Q2"
                        }))
                    }
                }
            },
            ["success"] = 1
        };

        var lookup = ProviderStubs.Get(
            "/wikidata/w/api.php",
            ("action", ProviderStubs.EqualTo("wbgetentities")),
            ("ids", ProviderStubs.Containing(itemId)));

        await stubs.RespondAsync(lookup, entities);
        return await stubs.RespondAsync(WikidataSearch, search);
    }

    /// <summary>Nominatim answers the searches for the venue with the status.</summary>
    public Task<Guid> NominatimFailsAsync(int status) => stubs.FailAsync(NominatimSearch, status);

    /// <summary>
    /// Wikidata answers the searches for the venue with the status. A 429 carries <c>Retry-After: 1</c>: without it
    /// the client waits out its own backoff (1, 2 and 4 seconds) before every retry.
    /// </summary>
    public Task<Guid> WikidataFailsAsync(int status) =>
        stubs.FailAsync(WikidataSearch, status, status == 429 ? TimeSpan.FromSeconds(1) : null);

    /// <summary>The number of Nominatim searches for the venue since the start of the test.</summary>
    public Task<int> NominatimRequestsAsync() => stubs.CountRequestsAsync(NominatimSearch);

    /// <summary>
    /// The number of Wikidata searches for the venue since the start of the test: two when nothing is found for a
    /// venue with a city (name and city, then the name alone), one when the first query finds the venue.
    /// </summary>
    public Task<int> WikidataRequestsAsync() => stubs.CountRequestsAsync(WikidataSearch);

    private static JsonObject Claim(string dataType, string valueType, JsonObject value) => new()
    {
        ["mainsnak"] = new JsonObject
        {
            ["snaktype"] = "value",
            ["datatype"] = dataType,
            ["datavalue"] = new JsonObject { ["value"] = value, ["type"] = valueType }
        },
        ["type"] = "statement",
        ["rank"] = "normal"
    };
}
