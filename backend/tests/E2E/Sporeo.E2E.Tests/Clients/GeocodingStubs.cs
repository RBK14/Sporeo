using System.Globalization;
using System.Text.Json.Nodes;

namespace Sporeo.E2E.Tests.Clients;

/// <summary>
/// The answers of the geocoding providers for one venue, matched by a text unique to the venue (its name).
/// </summary>
/// <remarks>
/// location-api asks Nominatim first (<c>/nominatim/search?q=name, [street,] [city,] country</c>) and Google only when
/// Nominatim has no usable answer (<c>/google/maps/api/geocode/json?address=...</c>). Without an answer of the test,
/// the recorded fallbacks apply: Nominatim finds nothing and Google answers ZERO_RESULTS.
/// </remarks>
public sealed class GeocodingStubs(ProviderStubs stubs, string venueName)
{
    /// <summary>The Nominatim searches for the venue.</summary>
    public JsonObject NominatimSearch => ProviderStubs.Get("/nominatim/search", ("q", ProviderStubs.Containing(venueName)));

    /// <summary>The Google geocoding requests for the venue.</summary>
    public JsonObject GoogleGeocode =>
        ProviderStubs.Get("/google/maps/api/geocode/json", ("address", ProviderStubs.Containing(venueName)));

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

    /// <summary>Nominatim answers the searches for the venue with the status.</summary>
    public Task<Guid> NominatimFailsAsync(int status) => stubs.FailAsync(NominatimSearch, status);

    /// <summary>Google answers the requests for the venue with the status.</summary>
    public Task<Guid> GoogleFailsAsync(int status) => stubs.FailAsync(GoogleGeocode, status);

    /// <summary>The number of Nominatim searches for the venue since the start of the test.</summary>
    public Task<int> NominatimRequestsAsync() => stubs.CountRequestsAsync(NominatimSearch);

    /// <summary>The number of Google requests for the venue since the start of the test.</summary>
    public Task<int> GoogleRequestsAsync() => stubs.CountRequestsAsync(GoogleGeocode);
}
