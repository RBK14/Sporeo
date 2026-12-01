// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Sporeo.E2E.Tests.Clients;
using Sporeo.E2E.Tests.Infrastructure;
using Sporeo.Fixtures.Contracts.Venues.Requests;
using Sporeo.Fixtures.Contracts.Venues.Responses;

namespace Sporeo.E2E.Tests.UseCases;

// UC-10 Geocoding of a sports venue
// Postcondition: the venue has coordinates and is included in the search, or waits for a review by the administrator.
//
// Every test adds a venue of its own, named uniquely, so the answers of the stubs and the requests in their journal
// belong to that venue only. The venue is added through the admin API, which starts the same flow as a venue the
// synchronization creates (UC-08 step 7).
public sealed class Uc10GeocodingTests(E2EEnvironment environment) : E2ETest(environment)
{
    private const double Latitude = 50.0619;
    private const double Longitude = 19.9369;
    private const string City = "Kraków";

    [Fact]
    public async Task Main_scenario_a_venue_without_coordinates_is_located_and_its_result_cached()
    {
        var name = UniqueName("Arena");
        var geocoding = new GeocodingStubs(Stubs, name);
        await geocoding.NominatimFindsAsync(Latitude, Longitude, City);

        var venueId = await Admin.CreateVenueAsync(new CreateVenueRequest(name, null, City, "Poland", null, null));

        var venue = await WaitForGeocodingAsync(venueId, "Resolved");
        venue.Coordinates!.Latitude.Should().BeApproximately(Latitude, 1e-6);
        venue.Coordinates.Longitude.Should().BeApproximately(Longitude, 1e-6);
        (await geocoding.NominatimRequestsAsync()).Should().Be(1);
        (await geocoding.WikidataRequestsAsync()).Should().Be(0, "Nominatim found the venue, so the fallback is not asked");
    }

    [Fact]
    public async Task Alternative_1a_a_venue_that_has_coordinates_is_not_geocoded()
    {
        var name = UniqueName("Arena");
        var geocoding = new GeocodingStubs(Stubs, name);

        var venueId = await Admin.CreateVenueAsync(new CreateVenueRequest(name, null, City, "Poland", Latitude, Longitude));

        (await Admin.GetVenueAsync(venueId)).Geocoding.Status.Should().Be("Resolved");
        await Consistently.For(
            TimeSpan.FromSeconds(5),
            geocoding.NominatimRequestsAsync,
            count => count == 0,
            "no geocoding request for a venue that has coordinates");
    }

    [Fact]
    public async Task Alternative_3a_the_same_address_is_located_from_the_cache_without_asking_the_provider()
    {
        var name = UniqueName("Arena");
        var geocoding = new GeocodingStubs(Stubs, name);
        await geocoding.NominatimFindsAsync(Latitude, Longitude, City);
        var firstId = await Admin.CreateVenueAsync(new CreateVenueRequest(name, null, City, "Poland", null, null));
        await WaitForGeocodingAsync(firstId, "Resolved");

        // A second venue at the same address, e.g. the provider listing it again under another id.
        var secondId = await Admin.CreateVenueAsync(new CreateVenueRequest(name, null, City, "Poland", null, null));

        var second = await WaitForGeocodingAsync(secondId, "Resolved");
        second.Coordinates!.Latitude.Should().BeApproximately(Latitude, 1e-6);
        (await geocoding.NominatimRequestsAsync()).Should().Be(1, "the second venue is located from the cache");
    }

    [Fact]
    public async Task Alternative_4a_a_rate_limited_geocoding_is_retried_later()
    {
        var name = UniqueName("Arena");
        var geocoding = new GeocodingStubs(Stubs, name);
        var rateLimit = await geocoding.NominatimFailsAsync(429);

        var venueId = await Admin.CreateVenueAsync(new CreateVenueRequest(name, null, City, "Poland", null, null));

        await Eventually.Until(geocoding.NominatimRequestsAsync, count => count > 0, "Nominatim was asked for the venue");
        (await Admin.GetVenueAsync(venueId)).Geocoding.Status.Should().Be("Pending", "a rate limit is not an answer");

        // The provider accepts requests again: the redelivered command locates the venue.
        await Stubs.RemoveMappingAsync(rateLimit);
        await geocoding.NominatimFindsAsync(Latitude, Longitude, City);

        await WaitForGeocodingAsync(venueId, "Resolved");
        (await geocoding.WikidataRequestsAsync()).Should().Be(0, "a rate limit is waited out, not passed to the fallback");
    }

    [Fact]
    public async Task Alternative_4b_a_venue_no_provider_finds_is_left_for_the_review_of_the_administrator()
    {
        // No answer of the test: Nominatim finds nothing and Wikidata answers an empty search.
        var name = UniqueName("Arena");
        var geocoding = new GeocodingStubs(Stubs, name);

        var venueId = await Admin.CreateVenueAsync(new CreateVenueRequest(name, null, City, "Poland", null, null));

        var venue = await WaitForGeocodingAsync(venueId, "NotFound");
        venue.Coordinates.Should().BeNull();
        venue.Geocoding.ErrorCode.Should().Be("Geocoding.NotFound");
        (await geocoding.NominatimRequestsAsync()).Should().Be(1);
        (await geocoding.WikidataRequestsAsync()).Should().Be(2, "Wikidata is searched for the name with the city, then for the name alone");
    }

    [Fact]
    public async Task Alternative_4c_a_venue_nominatim_misses_is_located_by_wikidata()
    {
        // No answer of the test for Nominatim (it finds nothing); Wikidata knows the venue as a stadium.
        var name = UniqueName("Arena");
        var geocoding = new GeocodingStubs(Stubs, name);
        await geocoding.WikidataFindsAsync(Latitude, Longitude);

        var venueId = await Admin.CreateVenueAsync(new CreateVenueRequest(name, null, City, "Poland", null, null));

        var venue = await WaitForGeocodingAsync(venueId, "Resolved");
        venue.Coordinates!.Latitude.Should().BeApproximately(Latitude, 1e-6);
        venue.Coordinates.Longitude.Should().BeApproximately(Longitude, 1e-6);
        (await geocoding.NominatimRequestsAsync()).Should().Be(1);
        (await geocoding.WikidataRequestsAsync()).Should().Be(1, "the search for the name with the city already finds the venue");
    }

    [Fact]
    public async Task Alternative_6a_coordinates_set_by_hand_meanwhile_take_precedence_over_the_geocoded_ones()
    {
        var name = UniqueName("Arena");
        var geocoding = new GeocodingStubs(Stubs, name);
        var answerDelay = TimeSpan.FromSeconds(5);
        await geocoding.NominatimFindsAsync(Latitude, Longitude, City, answerDelay);

        var venueId = await Admin.CreateVenueAsync(new CreateVenueRequest(name, null, City, "Poland", null, null));
        await Eventually.Until(geocoding.NominatimRequestsAsync, count => count > 0, "Nominatim was asked for the venue");

        // While Nominatim takes its time, the administrator sets the location.
        const double manualLatitude = 52.2297;
        const double manualLongitude = 21.0122;
        await Admin.SetVenueLocationAsync(
            venueId, new UpdateVenueCoordinatesRequest(manualLatitude, manualLongitude, null, "Warszawa", "Poland"));

        // The geocoded result arrives within a second of the answer; the venue keeps the coordinates set by hand.
        await Consistently.For(
            answerDelay + TimeSpan.FromSeconds(5),
            () => Admin.GetVenueAsync(venueId),
            venue => venue.Coordinates is { Latitude: manualLatitude, Longitude: manualLongitude },
            "the coordinates set by hand");
    }

    [Fact]
    public async Task Alternative_6b_a_geocoding_that_keeps_failing_is_set_aside_once_its_retries_are_exhausted()
    {
        // Nominatim fails, so location-api asks Wikidata, which keeps rate limiting: every attempt fails with an error
        // a retry could fix. The Wikidata client retries a 429 itself (the Retry-After: 1 of the stub keeps each wait
        // short) and then reports Geocoding.RateLimited, so the command is redelivered. The client has no circuit breaker;
        // a 429 is used because it is the error that is retried, not because a 5xx would affect the next tests.
        var name = UniqueName("Arena");
        var geocoding = new GeocodingStubs(Stubs, name);
        await geocoding.NominatimFailsAsync(500);
        await geocoding.WikidataFailsAsync(429);

        var venueId = await Admin.CreateVenueAsync(new CreateVenueRequest(name, null, City, "Poland", null, null));

        // The environment retries within seconds (Sporeo.E2E.AppHost); the command is then dead-lettered.
        var venue = await WaitForGeocodingAsync(venueId, "Failed", TimeSpan.FromSeconds(60));
        venue.Geocoding.ErrorCode.Should().Be("Geocoding.RetriesExhausted");
        venue.Coordinates.Should().BeNull();
        (await geocoding.NominatimRequestsAsync()).Should().BeGreaterThan(1, "the command was retried before it was set aside");
    }

    [Fact]
    public async Task Requested_by_the_administrator_a_venue_not_found_is_geocoded_again_past_the_cached_miss()
    {
        var name = UniqueName("Arena");
        var geocoding = new GeocodingStubs(Stubs, name);
        var venueId = await Admin.CreateVenueAsync(new CreateVenueRequest(name, null, City, "Poland", null, null));
        await WaitForGeocodingAsync(venueId, "NotFound");

        // Nominatim knows the venue now; the miss cached by the first attempt must not hide it.
        await geocoding.NominatimFindsAsync(Latitude, Longitude, City);
        var retry = await Admin.RetryGeocodingAsync(venueId);

        retry.Queued.Should().Be(1);
        await WaitForGeocodingAsync(venueId, "Resolved");
        (await geocoding.NominatimRequestsAsync()).Should().Be(2);
    }

    private Task<AdminVenueDetailsResponse> WaitForGeocodingAsync(Guid venueId, string status, TimeSpan? timeout = null) =>
        Eventually.Until(
            () => Admin.GetVenueAsync(venueId),
            venue => venue.Geocoding.Status == status,
            $"the geocoding status of the venue is {status}",
            timeout);
}
