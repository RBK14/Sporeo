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
    [InlineData("/api/v1/admin/venues?geocodingStatuses=Bogus")]
    [InlineData("/api/v1/admin/venues?geocodingStatuses=NotFound,Bogus")]
    public async Task GetAdminVenues_WithUnknownGeocodingStatus_ShouldReturnValidationProblem(string url)
    {
        using var _ = await AssertValidationProblemAsync(url, "geocodingStatuses", "AdminFilters.InvalidGeocodingStatus");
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

    private Task<JsonDocument> AssertValidationProblemAsync(string url, string propertyName, string code) =>
        AssertValidationProblemAsync(HttpMethod.Get, url, propertyName, code);

    private async Task<JsonDocument> AssertValidationProblemAsync(HttpMethod method, string url, string propertyName, string code)
    {
        var client = _factory.CreateClient();

        var response = await client.SendAsync(new HttpRequestMessage(method, url));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        body.RootElement.GetProperty("errors").TryGetProperty(propertyName, out _).Should().BeTrue();
        body.RootElement.GetProperty("codes").EnumerateArray()
            .Select(element => element.GetString())
            .Should().Contain(code);

        return body;
    }
}
