using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Location.Core.Model;
using Sporeo.Location.Core.Search.Abstractions;
using Sporeo.Testing.AspNetCore;
using Errors = Sporeo.Location.Core.Common.Errors;

namespace Sporeo.Location.Api.Tests.Endpoints;

public sealed class LocationSearchEndpointsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string SessionToken = "6f1c2c1e-6c0a-4d8e-9b8a-1f2e3d4c5b6a";
    private const string Gateway = "10.0.0.4";

    private readonly WebApplicationFactory<Program> _baseFactory;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly FakeSearchService _searchService = new();

    public LocationSearchEndpointsTests(WebApplicationFactory<Program> factory)
    {
        _baseFactory = factory;

        // High limits keep the tests independent of each other; the limits themselves are tested separately.
        _factory = CreateFactory(autocompleteLimit: 1000, detailsLimit: 1000);
    }

    private WebApplicationFactory<Program> CreateFactory(int autocompleteLimit, int detailsLimit) =>
        _baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Search:RateLimiting:Autocomplete:PermitLimit", autocompleteLimit.ToString());
            builder.UseSetting("Search:RateLimiting:Details:PermitLimit", detailsLimit.ToString());
            builder.UseSetting("ConnectionStrings:location-db", "Server=127.0.0.1,1433;Database=Location;User ID=sa;Password=placeholder;TrustServerCertificate=true");
            builder.UseSetting("ConnectionStrings:redis", "localhost:6379");
            builder.UseSetting("ConnectionStrings:rabbitmq", "amqp://guest:guest@localhost:5672");
            builder.UseSetting("Geocoding:Google:ApiKey", "google-test-key");
            builder.UseSetting("Search:Google:ApiKey", "places-test-key");
            builder.UseSetting("ForwardedHeaders:KnownProxies:0", Gateway);

            builder.ConfigureTestServices(services =>
            {
                // The bus is not needed by the search endpoints and must not try to reach RabbitMQ.
                services.RemoveAll<IHostedService>();
                services.RemoveAll<ISearchService>();
                services.AddSingleton<ISearchService>(_searchService);
                services.AddTestRemoteIpAddress();
            });
        });

    [Fact]
    public async Task Autocomplete_WhenClientExceedsItsLimit_ShouldReturnTooManyRequestsWithRetryAfter()
    {
        using var factory = CreateFactory(autocompleteLimit: 2, detailsLimit: 1000);
        var client = factory.CreateClient();
        var url = $"/api/v1/locations/autocomplete?input=Krak&sessionToken={SessionToken}";

        (await client.GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await client.GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.OK);
        var response = await client.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter.Should().NotBeNull();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        body.RootElement.GetProperty("code").GetString().Should().Be("Search.TooManyRequests");
    }

    [Fact]
    public async Task Autocomplete_BehindTheTrustedProxy_ShouldLimitEachClientSeparately()
    {
        using var factory = CreateFactory(autocompleteLimit: 1, detailsLimit: 1000);
        var client = factory.CreateClient();

        (await AutocompleteAsync(client, Gateway, forwardedFor: "203.0.113.1")).Should().Be(HttpStatusCode.OK);
        (await AutocompleteAsync(client, Gateway, forwardedFor: "203.0.113.1")).Should().Be(HttpStatusCode.TooManyRequests);
        (await AutocompleteAsync(client, Gateway, forwardedFor: "203.0.113.2")).Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Autocomplete_FromAnUntrustedSender_ShouldIgnoreItsForwardedFor()
    {
        using var factory = CreateFactory(autocompleteLimit: 1, detailsLimit: 1000);
        var client = factory.CreateClient();

        (await AutocompleteAsync(client, "198.51.100.7", forwardedFor: "203.0.113.1")).Should().Be(HttpStatusCode.OK);
        (await AutocompleteAsync(client, "198.51.100.7", forwardedFor: "203.0.113.2"))
            .Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task Details_WhenAutocompleteLimitIsExhausted_ShouldStillBeAllowed()
    {
        _searchService.DetailsResult = new PlaceDetails("place-1", null, Coordinates.Create(50.0647, 19.945).Value);
        using var factory = CreateFactory(autocompleteLimit: 1, detailsLimit: 1000);
        var client = factory.CreateClient();

        await client.GetAsync($"/api/v1/locations/autocomplete?input=Krak&sessionToken={SessionToken}");
        (await client.GetAsync($"/api/v1/locations/autocomplete?input=Krak&sessionToken={SessionToken}"))
            .StatusCode.Should().Be(HttpStatusCode.TooManyRequests);

        var response = await client.GetAsync($"/api/v1/locations/place-1?sessionToken={SessionToken}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Autocomplete_ShouldReturnSuggestions()
    {
        _searchService.AutocompleteResult = Result.Success<IReadOnlyList<PlaceSuggestion>>(
            [new PlaceSuggestion("place-1", "Kraków, Polska", "Kraków", "Polska")]);
        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/locations/autocomplete?input=Krak&sessionToken={SessionToken}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var suggestion = body.RootElement.EnumerateArray().Should().ContainSingle().Subject;
        suggestion.GetProperty("placeId").GetString().Should().Be("place-1");
        suggestion.GetProperty("mainText").GetString().Should().Be("Kraków");
        suggestion.GetProperty("secondaryText").GetString().Should().Be("Polska");
        _searchService.LastSessionToken.Should().Be(SessionToken);
    }

    [Fact]
    public async Task Autocomplete_WithoutSessionToken_ShouldReturnValidationProblem()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/locations/autocomplete?input=Krak");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        body.RootElement.GetProperty("errors").GetProperty("sessionToken").EnumerateArray()
            .Select(fieldError => fieldError.GetProperty("code").GetString())
            .Should().Contain("Search.SessionTokenRequired");
    }

    [Fact]
    public async Task Autocomplete_WhenProviderIsUnavailable_ShouldReturnServiceUnavailable()
    {
        _searchService.AutocompleteResult = Result.Failure<IReadOnlyList<PlaceSuggestion>>(Errors.Search.ProviderUnavailable);
        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/locations/autocomplete?input=Krak&sessionToken={SessionToken}");

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        body.RootElement.GetProperty("code").GetString().Should().Be("Search.ProviderUnavailable");
    }

    [Fact]
    public async Task Details_ShouldReturnCoordinates()
    {
        _searchService.DetailsResult = new PlaceDetails("place-1", "Kraków, Polska", Coordinates.Create(50.0647, 19.945).Value);
        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/locations/place-1?sessionToken={SessionToken}&languageCode=en");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        body.RootElement.GetProperty("placeId").GetString().Should().Be("place-1");
        body.RootElement.GetProperty("formattedAddress").GetString().Should().Be("Kraków, Polska");
        body.RootElement.GetProperty("latitude").GetDouble().Should().Be(50.0647);
        body.RootElement.GetProperty("longitude").GetDouble().Should().Be(19.945);
        _searchService.LastLanguageCode.Should().Be("en");
    }

    [Fact]
    public async Task Details_WhenPlaceIsNotFound_ShouldReturnNotFound()
    {
        _searchService.DetailsResult = Result.Failure<PlaceDetails>(Errors.Search.PlaceNotFound);
        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/locations/place-1?sessionToken={SessionToken}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        body.RootElement.GetProperty("code").GetString().Should().Be("Search.PlaceNotFound");
    }

    [Fact]
    public async Task Details_WithInvalidPlaceId_ShouldReturnValidationProblemWithoutCallingProvider()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/locations/place%3Fx%3D1?sessionToken={SessionToken}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        body.RootElement.GetProperty("errors").EnumerateObject()
            .SelectMany(field => field.Value.EnumerateArray())
            .Select(fieldError => fieldError.GetProperty("code").GetString())
            .Should().Contain("Search.InvalidPlaceId");
        _searchService.LastSessionToken.Should().BeNull();
    }

    [Fact]
    public async Task UnknownRoute_ShouldReturnNotFoundProblemWithCode()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/unknown");

        // The status code pages give the empty 404 of routing a body, and the problem its code.
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (response.Content.Headers.ContentType?.MediaType).Should().Be("application/problem+json");
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        body.RootElement.GetProperty("code").GetString().Should().Be("Request.NotFound");
    }

    private static async Task<HttpStatusCode> AutocompleteAsync(HttpClient client, string sender, string forwardedFor)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/v1/locations/autocomplete?input=Krak&sessionToken={SessionToken}").From(sender);
        request.Headers.Add("X-Forwarded-For", forwardedFor);

        using var response = await client.SendAsync(request);

        return response.StatusCode;
    }

    private sealed class FakeSearchService : ISearchService
    {
        public Result<IReadOnlyList<PlaceSuggestion>> AutocompleteResult { get; set; } =
            Result.Success<IReadOnlyList<PlaceSuggestion>>([]);

        public Result<PlaceDetails> DetailsResult { get; set; } = Result.Failure<PlaceDetails>(Errors.Search.PlaceNotFound);

        public string? LastSessionToken { get; private set; }

        public string? LastLanguageCode { get; private set; }

        public Task<Result<IReadOnlyList<PlaceSuggestion>>> AutocompleteAsync(
            string input,
            string sessionToken,
            string? languageCode,
            CancellationToken cancellationToken = default)
        {
            LastSessionToken = sessionToken;
            LastLanguageCode = languageCode;
            return Task.FromResult(AutocompleteResult);
        }

        public Task<Result<PlaceDetails>> GetPlaceDetailsAsync(
            string placeId,
            string sessionToken,
            string? languageCode,
            CancellationToken cancellationToken = default)
        {
            LastSessionToken = sessionToken;
            LastLanguageCode = languageCode;
            return Task.FromResult(DetailsResult);
        }
    }
}
