// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Sporeo.Fixtures.Contracts.Catalogs.Requests;
using Sporeo.Fixtures.Contracts.Catalogs.Responses;
using Sporeo.Fixtures.Contracts.Common;
using Sporeo.Fixtures.Contracts.Fixtures.Requests;
using Sporeo.Fixtures.Contracts.Fixtures.Responses;
using Sporeo.Fixtures.Contracts.Leagues.Responses;
using Sporeo.Fixtures.Contracts.Venues.Requests;
using Sporeo.Fixtures.Contracts.Venues.Responses;

namespace Sporeo.E2E.Tests.Clients;

/// <summary>
/// The admin API through the gateway, signed in as the administrator the environment seeds: arranges the data of a
/// test and reads the outcome of the background flows.
/// </summary>
public sealed class AdminApi : IDisposable
{
    // The administrator of Sporeo.E2E.AppHost (Parameters:identity-admin-password in its appsettings.json) and the
    // OAuth client of the panel, whose tokens carry the Admin role.
    private const string AdminEmail = "admin@sporeo.local";
    private const string AdminPassword = "e2e-Admin-P@ssw0rd";
    private const string PanelClientId = "sporeo-web";

    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _http;
    private string? _accessToken;
    private DateTimeOffset _tokenExpiresAt;

    public AdminApi(Uri gateway)
    {
        _http = new HttpClient { BaseAddress = gateway };
    }

    /// <summary>
    /// The sports and leagues of the provider catalog the worker caches, all pages.
    /// </summary>
    public async Task<IReadOnlyList<CatalogSportResponse>> GetCatalogAsync()
    {
        var sports = new List<CatalogSportResponse>();
        var pageNumber = 1;

        while (true)
        {
            var page = await GetAsync<PagedResponse<CatalogSportResponse>>(
                $"api/v1/admin/catalogs?pageNumber={pageNumber}&pageSize=50");
            sports.AddRange(page.Items);

            if (!page.HasNextPage)
                return sports;

            pageNumber++;
        }
    }

    /// <summary>
    /// Asks the worker to refresh the catalog, as the button of the panel does.
    /// </summary>
    public Task RefreshCatalogAsync() => SendAsync(HttpMethod.Post, "api/v1/admin/catalogs/refresh");

    /// <summary>
    /// Switches on the monitoring of a league of the provider catalog, as the catalog page of the panel does (UC-05),
    /// which starts its initial synchronization; returns the id of the league.
    /// </summary>
    public async Task<Guid> MonitorAsync(string leagueProviderId)
    {
        var catalog = await GetCatalogAsync();
        var sport = catalog.Single(s => s.Leagues.Any(l => l.ProviderId == leagueProviderId));
        var league = sport.Leagues.Single(l => l.ProviderId == leagueProviderId);

        await SendAsync(HttpMethod.Put, "api/v1/admin/catalogs/monitoring", new UpdateMonitoringRequest(
        [
            new UpdateMonitoringSportRequest(sport.Id, sport.ProviderId, sport.ProviderKey,
                [new UpdateMonitoringLeagueRequest(league.Id, league.ProviderId, league.ProviderKey, IsMonitored: true)])
        ]));

        catalog = await GetCatalogAsync();
        return catalog.SelectMany(s => s.Leagues).Single(l => l.ProviderId == leagueProviderId).Id
               ?? throw new InvalidOperationException($"League {leagueProviderId} has no id after it was monitored.");
    }

    /// <summary>Switches off the monitoring of a league, so the next runs of the sync leave it out.</summary>
    public Task StopMonitoringAsync(Guid leagueId) =>
        SendAsync(HttpMethod.Post, $"api/v1/admin/leagues/{leagueId}/monitoring/disable");

    public Task<AdminLeagueDetailsResponse> GetLeagueAsync(Guid leagueId) =>
        SendAsync<AdminLeagueDetailsResponse>(HttpMethod.Get, $"api/v1/admin/leagues/{leagueId}");

    /// <summary>The fixtures of a league, all pages.</summary>
    public async Task<IReadOnlyList<AdminFixtureListItemResponse>> GetFixturesAsync(Guid leagueId)
    {
        var fixtures = new List<AdminFixtureListItemResponse>();
        for (var pageNumber = 1; ; pageNumber++)
        {
            var page = await GetAsync<PagedResponse<AdminFixtureListItemResponse>>(
                $"api/v1/admin/fixtures?LeagueId={leagueId}&PageNumber={pageNumber}&PageSize=50");
            fixtures.AddRange(page.Items);

            if (!page.HasNextPage)
                return fixtures;
        }
    }

    /// <summary>The fixture the provider lists under the id, or <see langword="null"/> when there is none.</summary>
    public async Task<AdminFixtureDetailsResponse?> FindFixtureAsync(string providerId)
    {
        var page = await GetAsync<PagedResponse<AdminFixtureListItemResponse>>(
            $"api/v1/admin/fixtures?ProviderKey=thesportsdb&ProviderId={Uri.EscapeDataString(providerId)}&PageSize=10");

        return page.Items.Count == 0 ? null : await GetFixtureAsync(page.Items.Single().Id);
    }

    public Task<AdminFixtureDetailsResponse> GetFixtureAsync(Guid fixtureId) =>
        SendAsync<AdminFixtureDetailsResponse>(HttpMethod.Get, $"api/v1/admin/fixtures/{fixtureId}");

    /// <summary>Edits a fixture, which locks it from the synchronization.</summary>
    public Task UpdateFixtureAsync(Guid fixtureId, UpdateFixtureMetadataRequest fixture) =>
        SendAsync(HttpMethod.Put, $"api/v1/admin/fixtures/{fixtureId}", fixture);

    public Task DeleteFixtureAsync(Guid fixtureId) => SendAsync(HttpMethod.Delete, $"api/v1/admin/fixtures/{fixtureId}");

    /// <summary>The venue with exactly this name, or <see langword="null"/> when there is none.</summary>
    public async Task<AdminVenueDetailsResponse?> FindVenueAsync(string name)
    {
        var page = await GetAsync<PagedResponse<AdminVenueListItemResponse>>(
            $"api/v1/admin/venues?SearchTerm={Uri.EscapeDataString(name)}&PageSize=10");

        var venue = page.Items.SingleOrDefault(v => v.Name == name);
        return venue is null ? null : await GetVenueAsync(venue.Id);
    }

    /// <summary>
    /// The search of the mobile app (UC-01): the fixtures around the point. A public endpoint, called here with the
    /// token of the administrator, which it ignores.
    /// </summary>
    public Task<IReadOnlyList<NearbyFixtureListItemResponse>> GetNearbyFixturesAsync(
        double latitude, double longitude, double radiusInMeters = 5_000) =>
        SendAsync<IReadOnlyList<NearbyFixtureListItemResponse>>(
            HttpMethod.Get,
            string.Create(CultureInfo.InvariantCulture,
                $"api/v1/fixtures/nearby?Latitude={latitude}&Longitude={longitude}&RadiusInMeters={radiusInMeters}"));

    /// <summary>Adds a venue; without coordinates it is geocoded in the background.</summary>
    public async Task<Guid> CreateVenueAsync(CreateVenueRequest venue) =>
        (await SendAsync<CreateVenueResponse>(HttpMethod.Post, "api/v1/admin/venues", venue)).Id;

    public Task<AdminVenueDetailsResponse> GetVenueAsync(Guid venueId) =>
        SendAsync<AdminVenueDetailsResponse>(HttpMethod.Get, $"api/v1/admin/venues/{venueId}");

    /// <summary>Sets the location of a venue by hand, as the administrator does for a venue needing review.</summary>
    public Task SetVenueLocationAsync(Guid venueId, UpdateVenueCoordinatesRequest location) =>
        SendAsync(HttpMethod.Put, $"api/v1/admin/venues/{venueId}/location", location);

    /// <summary>Queues venues without coordinates for another geocoding attempt.</summary>
    public Task<RetryVenueGeocodingResponse> RetryGeocodingAsync(params Guid[] venueIds) =>
        SendAsync<RetryVenueGeocodingResponse>(
            HttpMethod.Post, "api/v1/admin/venues/geocoding/retry", new RetryVenueGeocodingRequest(venueIds));

    private Task<T> GetAsync<T>(string path) => SendAsync<T>(HttpMethod.Get, path);

    private async Task<T> SendAsync<T>(HttpMethod method, string path, object? body = null)
    {
        using var response = await SendRawAsync(method, path, body);
        return await response.Content.ReadFromJsonAsync<T>(Json)
               ?? throw new InvalidOperationException($"{method} {path} returned no body.");
    }

    private async Task SendAsync(HttpMethod method, string path, object? body = null)
    {
        using var response = await SendRawAsync(method, path, body);
    }

    // Any answer other than a success fails the call with its status and body, so a test failure names the cause.
    private async Task<HttpResponseMessage> SendRawAsync(HttpMethod method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await GetAccessTokenAsync());
        if (body is not null)
            request.Content = JsonContent.Create(body, options: Json);

        var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            var content = await response.Content.ReadAsStringAsync();
            response.Dispose();
            throw new InvalidOperationException($"{method} {path} answered {(int)response.StatusCode}: {content}");
        }

        return response;
    }

    // A new password grant shortly before the token expires; no refresh token, so nothing rotates between tests.
    private async Task<string> GetAccessTokenAsync()
    {
        if (_accessToken is not null && DateTimeOffset.UtcNow < _tokenExpiresAt)
            return _accessToken;

        using var response = await _http.PostAsync("connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = PanelClientId,
            ["username"] = AdminEmail,
            ["password"] = AdminPassword
        }));

        var content = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Sign-in of the administrator answered {(int)response.StatusCode}: {content}");

        var token = JsonSerializer.Deserialize<TokenResponse>(content, Json)
                    ?? throw new InvalidOperationException("The token endpoint returned no body.");

        _accessToken = token.AccessToken;
        _tokenExpiresAt = DateTimeOffset.UtcNow.AddSeconds(token.ExpiresIn - 30);
        return _accessToken;
    }

    public void Dispose() => _http.Dispose();

    private sealed record TokenResponse(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("expires_in")] int ExpiresIn);
}
