using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Sporeo.Fixtures.Api.Tests.Endpoints;

public sealed class AdminEndpointsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public AdminEndpointsTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:fixtures-db", "Server=127.0.0.1,1433;Database=fixtures;User ID=sa;Password=placeholder;TrustServerCertificate=true");
            builder.UseSetting("ConnectionStrings:redis", "localhost:6379");
            builder.UseSetting("ExternalProviders:TheSportsDb:BaseUrl", "https://www.thesportsdb.com/api/v1/json/");
            builder.UseSetting("ExternalProviders:TheSportsDb:ApiKey", "test-api-key");
            builder.UseSetting("ExternalProviders:TheSportsDb:RequestsPerMinute", "30");
            builder.UseSetting("ExternalProviders:Nominatim:BaseUrl", "https://nominatim.openstreetmap.org");
            builder.UseSetting("ExternalProviders:Nominatim:UserAgent", "Sporeo/1.0 (fixtures-api; contact@sporeo.app)");
            builder.UseSetting("ExternalProviders:Nominatim:MinRequestInterval", "00:00:01");
            builder.UseSetting("ExternalProviders:Nominatim:FoundCacheTtl", "90.00:00:00");
            builder.UseSetting("ExternalProviders:Nominatim:MissCacheTtl", "30.00:00:00");
            builder.UseSetting("ApiDocumentation:Enabled", "false");
        });
    }

    [Theory]
    [InlineData("/api/v1/admin/fixtures?sportId=00000000-0000-0000-0000-000000000000", "sportId")]
    [InlineData("/api/v1/admin/fixtures?leagueId=00000000-0000-0000-0000-000000000000", "leagueId")]
    [InlineData("/api/v1/admin/fixtures?seasonId=00000000-0000-0000-0000-000000000000", "seasonId")]
    [InlineData("/api/v1/admin/fixtures?venueId=00000000-0000-0000-0000-000000000000", "venueId")]
    [InlineData("/api/v1/admin/fixtures/00000000-0000-0000-0000-000000000000", "fixtureId")]
    [InlineData("/api/v1/admin/leagues?sportId=00000000-0000-0000-0000-000000000000", "sportId")]
    [InlineData("/api/v1/admin/leagues/00000000-0000-0000-0000-000000000000", "leagueId")]
    [InlineData("/api/v1/admin/sports/00000000-0000-0000-0000-000000000000", "sportId")]
    [InlineData("/api/v1/admin/venues/00000000-0000-0000-0000-000000000000", "venueId")]
    public async Task AdminEndpoints_WithEmptyId_ShouldReturnValidationProblem(string url, string propertyName)
    {
        using var _ = await AssertValidationProblemAsync(url, propertyName, "AdminFilters.EmptyId");
    }

    [Theory]
    [InlineData("/api/v1/admin/sports/00000000-0000-0000-0000-000000000000", "sportId")]
    [InlineData("/api/v1/admin/leagues/00000000-0000-0000-0000-000000000000", "leagueId")]
    [InlineData("/api/v1/admin/seasons/00000000-0000-0000-0000-000000000000", "seasonId")]
    [InlineData("/api/v1/admin/venues/00000000-0000-0000-0000-000000000000", "venueId")]
    [InlineData("/api/v1/admin/fixtures/00000000-0000-0000-0000-000000000000", "fixtureId")]
    public async Task DeleteEndpoints_WithEmptyId_ShouldReturnValidationProblem(string url, string propertyName)
    {
        using var _ = await AssertValidationProblemAsync(HttpMethod.Delete, url, propertyName, "AdminFilters.EmptyId");
    }

    [Theory]
    [InlineData("/api/v1/admin/fixtures?statuses=Scheduled&statuses=Bogus")]
    [InlineData("/api/v1/admin/fixtures?statuses=7")]
    [InlineData("/api/v1/admin/fixtures?statuses=1")]
    [InlineData("/api/v1/admin/fixtures?statuses=Postponed,Bogus")]
    [InlineData("/api/v1/admin/fixtures?statuses=Scheduled%7CFinished")]
    public async Task GetAdminFixtures_WithUnknownStatus_ShouldReturnValidationProblem(string url)
    {
        using var _ = await AssertValidationProblemAsync(url, "statuses", "AdminFilters.InvalidFixtureStatus");
    }

    [Theory]
    [InlineData("/api/v1/admin/fixtures?syncStates=Bogus")]
    [InlineData("/api/v1/admin/fixtures?syncStates=LocalOnly,Bogus")]
    [InlineData("/api/v1/admin/fixtures?syncStates=2")]
    public async Task GetAdminFixtures_WithUnknownSyncState_ShouldReturnValidationProblem(string url)
    {
        using var _ = await AssertValidationProblemAsync(url, "syncStates", "AdminFilters.InvalidSyncState");
    }

    [Theory]
    [InlineData("/api/v1/admin/venues?geocodingStatuses=Bogus")]
    [InlineData("/api/v1/admin/venues?geocodingStatuses=NotFound,Bogus")]
    public async Task GetAdminVenues_WithUnknownGeocodingStatus_ShouldReturnValidationProblem(string url)
    {
        using var _ = await AssertValidationProblemAsync(url, "geocodingStatuses", "AdminFilters.InvalidGeocodingStatus");
    }

    [Theory]
    [InlineData("/api/v1/admin/fixtures?providerKey=sportsdb")]
    [InlineData("/api/v1/admin/fixtures?providerKey=TheSportsDB&providerId=4328")]
    [InlineData("/api/v1/admin/leagues?providerKey=sportsdb")]
    [InlineData("/api/v1/admin/sports?providerKey=TheSportsDB")]
    public async Task AdminLists_WithUnknownProviderKey_ShouldReturnValidationProblem(string url)
    {
        using var _ = await AssertValidationProblemAsync(url, "providerKey", "AdminFilters.UnknownProvider");
    }

    [Fact]
    public async Task GetExternalProviders_ShouldListSupportedProvidersWithKeysAndDisplayNames()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/admin/providers");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var provider = body.RootElement.EnumerateArray().Should().ContainSingle().Subject;
        provider.GetProperty("key").GetString().Should().Be("thesportsdb");
        provider.GetProperty("displayName").GetString().Should().Be("TheSportsDB");
    }

    [Fact]
    public async Task GetAdminFixtures_WithApplicationValidationFailure_ShouldReturnCamelCaseErrorKeys()
    {
        var searchTerm = new string('a', 101);

        using var body = await AssertValidationProblemAsync(
            $"/api/v1/admin/fixtures?searchTerm={searchTerm}",
            "searchTerm",
            "AdminFixtureFilters.SearchTermTooLong");

        body.RootElement.GetProperty("errors").TryGetProperty("SearchTerm", out _).Should().BeFalse();
    }

    [Fact]
    public async Task GetAdminSports_WithTooLongSearchTerm_ShouldReturnValidationProblem()
    {
        var searchTerm = new string('a', 101);

        using var _ = await AssertValidationProblemAsync(
            $"/api/v1/admin/sports?searchTerm={searchTerm}",
            "searchTerm",
            "AdminSportFilters.SearchTermTooLong");
    }

    [Fact]
    public async Task GetAdminFixtures_WithInvalidPageSize_ShouldReturnCamelCaseErrorKeys()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/admin/fixtures?pageSize=0");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        body.RootElement.GetProperty("errors").EnumerateObject()
            .Select(property => property.Name)
            .Should().NotBeEmpty()
            .And.OnlyContain(name => char.IsLower(name[0]));
        body.RootElement.GetProperty("codes").EnumerateArray()
            .Select(element => element.GetString())
            .Should().Contain("Pagination.InvalidPageSize");
    }

    [Theory]
    [InlineData("PUT", "/api/v1/admin/fixtures/00000000-0000-0000-0000-000000000000", """{"name":"A vs B","startDate":"2026-11-01T18:00:00Z"}""", "fixtureId")]
    [InlineData("PUT", "/api/v1/admin/fixtures/00000000-0000-0000-0000-000000000000/status", """{"status":"Cancelled"}""", "fixtureId")]
    [InlineData("POST", "/api/v1/admin/fixtures/00000000-0000-0000-0000-000000000000/unlock-sync", null, "fixtureId")]
    [InlineData("PUT", "/api/v1/admin/venues/00000000-0000-0000-0000-000000000000/location", """{"latitude":52.2,"longitude":21.0}""", "venueId")]
    [InlineData("POST", "/api/v1/admin/venues/00000000-0000-0000-0000-000000000000/unlock-sync", null, "venueId")]
    [InlineData("PUT", "/api/v1/admin/venues/00000000-0000-0000-0000-000000000000", """{"name":"National Stadium"}""", "venueId")]
    [InlineData("PUT", "/api/v1/admin/leagues/00000000-0000-0000-0000-000000000000", """{"name":"Ekstraklasa"}""", "leagueId")]
    [InlineData("POST", "/api/v1/admin/leagues/00000000-0000-0000-0000-000000000000/monitoring/enable", null, "leagueId")]
    [InlineData("POST", "/api/v1/admin/leagues/00000000-0000-0000-0000-000000000000/monitoring/disable", null, "leagueId")]
    [InlineData("POST", "/api/v1/admin/leagues/00000000-0000-0000-0000-000000000000/unlock-sync", null, "leagueId")]
    [InlineData("POST", "/api/v1/admin/seasons/00000000-0000-0000-0000-000000000000/set-current", null, "seasonId")]
    [InlineData("PUT", "/api/v1/admin/sports/00000000-0000-0000-0000-000000000000", """{"name":"Football"}""", "sportId")]
    public async Task AdminCommandEndpoints_WithEmptyId_ShouldReturnValidationProblem(
        string method,
        string url,
        string? json,
        string propertyName)
    {
        using var _ = await AssertValidationProblemAsync(new HttpMethod(method), url, propertyName, "AdminFilters.EmptyId", json);
    }

    [Theory]
    [InlineData("/api/v1/admin/fixtures/{0}", """{"name":"A vs B"}""", "startDate")]
    [InlineData("/api/v1/admin/venues/{0}/location", """{"longitude":21.0,"country":"Poland"}""", "latitude")]
    [InlineData("/api/v1/admin/venues/{0}/location", """{"latitude":52.2,"country":"Poland"}""", "longitude")]
    public async Task AdminUpdateEndpoints_WithMissingRequiredField_ShouldReturnValidationProblem(
        string urlTemplate,
        string json,
        string propertyName)
    {
        using var _ = await AssertValidationProblemAsync(
            HttpMethod.Put,
            string.Format(System.Globalization.CultureInfo.InvariantCulture, urlTemplate, Guid.NewGuid()),
            propertyName,
            "AdminCommands.FieldRequired",
            json);
    }

    [Theory]
    [InlineData("""{"name":"A vs B","startDate":"2026-11-01T18:00:00Z"}""", "sportId", "AdminCommands.FieldRequired")]
    [InlineData("""{"sportId":"00000000-0000-0000-0000-000000000000","name":"A vs B","startDate":"2026-11-01T18:00:00Z"}""", "sportId", "AdminFilters.EmptyId")]
    [InlineData("""{"sportId":"55555555-5555-5555-5555-555555555555","leagueId":"00000000-0000-0000-0000-000000000000","name":"A vs B","startDate":"2026-11-01T18:00:00Z"}""", "leagueId", "AdminFilters.EmptyId")]
    [InlineData("""{"sportId":"55555555-5555-5555-5555-555555555555","seasonId":"00000000-0000-0000-0000-000000000000","name":"A vs B","startDate":"2026-11-01T18:00:00Z"}""", "seasonId", "AdminFilters.EmptyId")]
    [InlineData("""{"sportId":"55555555-5555-5555-5555-555555555555","venueId":"00000000-0000-0000-0000-000000000000","name":"A vs B","startDate":"2026-11-01T18:00:00Z"}""", "venueId", "AdminFilters.EmptyId")]
    [InlineData("""{"sportId":"55555555-5555-5555-5555-555555555555","name":"A vs B"}""", "startDate", "AdminCommands.FieldRequired")]
    public async Task CreateFixture_WithMissingOrEmptyField_ShouldReturnValidationProblem(
        string json,
        string propertyName,
        string code)
    {
        using var _ = await AssertValidationProblemAsync(HttpMethod.Post, "/api/v1/admin/fixtures", propertyName, code, json);
    }

    [Theory]
    [InlineData("""{}""", "AdminCommands.FieldRequired")]
    [InlineData("""{"status":" "}""", "AdminCommands.FieldRequired")]
    [InlineData("""{"status":"Bogus"}""", "Fixture.InvalidStatus")]
    [InlineData("""{"status":"1"}""", "Fixture.InvalidStatus")]
    [InlineData("""{"status":"Scheduled,Cancelled"}""", "Fixture.InvalidStatus")]
    public async Task ChangeFixtureStatus_WithMissingOrUnknownStatus_ShouldReturnValidationProblem(string json, string code)
    {
        using var _ = await AssertValidationProblemAsync(
            HttpMethod.Put,
            $"/api/v1/admin/fixtures/{Guid.NewGuid()}/status",
            "status",
            code,
            json);
    }

    [Fact]
    public async Task UpdateFixtureMetadata_WithEmptyVenueId_ShouldReturnValidationProblem()
    {
        using var _ = await AssertValidationProblemAsync(
            HttpMethod.Put,
            $"/api/v1/admin/fixtures/{Guid.NewGuid()}",
            "venueId",
            "AdminFilters.EmptyId",
            """{"name":"A vs B","startDate":"2026-11-01T18:00:00Z","venueId":"00000000-0000-0000-0000-000000000000"}""");
    }

    [Theory]
    [InlineData("""{"name":" "}""", "name", "Venue.EmptyName")]
    [InlineData("""{"name":"National Stadium","latitude":52.2}""", "longitude", "AdminCommands.FieldRequired")]
    [InlineData("""{"name":"National Stadium","longitude":21.0}""", "latitude", "AdminCommands.FieldRequired")]
    [InlineData("""{"name":"National Stadium","city":"Warsaw"}""", "country", "Venue.Address.EmptyCountry")]
    public async Task CreateVenue_WithInvalidData_ShouldReturnValidationProblem(string json, string propertyName, string code)
    {
        using var _ = await AssertValidationProblemAsync(HttpMethod.Post, "/api/v1/admin/venues", propertyName, code, json);
    }

    [Fact]
    public async Task UpdateVenueMetadata_WithEmptyName_ShouldReturnValidationProblem()
    {
        using var _ = await AssertValidationProblemAsync(
            HttpMethod.Put,
            $"/api/v1/admin/venues/{Guid.NewGuid()}",
            "metadata.name",
            "Venue.EmptyName",
            """{"name":""}""");
    }

    [Fact]
    public async Task RetryVenueGeocoding_WithEmptyVenueId_ShouldReturnValidationProblem()
    {
        using var _ = await AssertValidationProblemAsync(
            HttpMethod.Post,
            "/api/v1/admin/venues/geocoding/retry",
            "venueIds",
            "AdminFilters.EmptyId",
            """{"venueIds":["00000000-0000-0000-0000-000000000000"]}""");
    }

    [Fact]
    public async Task RetryVenueGeocoding_WithoutVenues_ShouldReturnValidationProblem()
    {
        using var _ = await AssertValidationProblemAsync(
            HttpMethod.Post,
            "/api/v1/admin/venues/geocoding/retry",
            "Venue.GeocodingRetryEmpty",
            "Venue.GeocodingRetryEmpty",
            """{"venueIds":[]}""");
    }

    [Theory]
    [InlineData("/api/v1/admin/dashboard?recentFixturesLimit=0")]
    [InlineData("/api/v1/admin/dashboard?recentFixturesLimit=21")]
    public async Task GetAdminDashboard_WithLimitOutOfRange_ShouldReturnValidationProblem(string url)
    {
        using var _ = await AssertValidationProblemAsync(
            url, "recentFixturesLimit", "AdminDashboard.RecentFixturesLimitOutOfRange");
    }

    private Task<JsonDocument> AssertValidationProblemAsync(string url, string propertyName, string code) =>
        AssertValidationProblemAsync(HttpMethod.Get, url, propertyName, code);

    private async Task<JsonDocument> AssertValidationProblemAsync(
        HttpMethod method,
        string url,
        string propertyName,
        string code,
        string? json = null)
    {
        var client = _factory.CreateClient();

        var request = new HttpRequestMessage(method, url);
        if (json is not null)
            request.Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        body.RootElement.GetProperty("errors").TryGetProperty(propertyName, out _).Should().BeTrue();
        body.RootElement.GetProperty("codes").EnumerateArray()
            .Select(element => element.GetString())
            .Should().Contain(code);

        return body;
    }
}
