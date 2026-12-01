// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Http.Headers;
using FluentAssertions;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Application.Messaging;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.BuildingBlocks.Infrastructure;
using Sporeo.BuildingBlocks.Infrastructure.Health;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;
using Sporeo.Location.Core.Geocoding.Abstractions;
using Sporeo.Location.Core.Geocoding.Model;
using Sporeo.Location.Core.Search.Abstractions;
using Sporeo.Location.Infrastructure.Configuration;
using Sporeo.Location.Infrastructure.Persistence;
using Sporeo.Location.Infrastructure.Providers;
using Sporeo.Location.Infrastructure.Providers.Nominatim;
using Sporeo.Location.Infrastructure.Providers.GooglePlaces;
using Sporeo.Location.Infrastructure.Providers.Wikidata;
using Sporeo.Location.Infrastructure.Tests.Geocoding;
using Sporeo.Location.Infrastructure.Tests.Http;
using Sporeo.Location.Infrastructure.Tests.Search;

namespace Sporeo.Location.Infrastructure.Tests.Composition;

public sealed class LocationDependencyInjectionTests
{
    [Fact]
    public async Task ServiceProvider_WithValidateScopesAndValidateOnBuild_ShouldComposeSuccessfully()
    {
        // Mirrors the registrations of the Location API host; the bus is composed but never started.
        await using var provider = CreateServices().BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        });

        await using var scope = provider.CreateAsyncScope();
        var services = scope.ServiceProvider;

        services.GetRequiredService<IGeocodingService>().Should().BeOfType<FallbackGeocodingDecorator>();
        services.GetRequiredService<ISearchService>().Should().BeOfType<GooglePlacesSearchService>();
        services.GetRequiredService<LocationDbContext>().Should().NotBeNull();
        services.GetRequiredService<IEventBus>().Should().NotBeNull();
        services.GetRequiredService<IOptions<EventBusRetryOptions>>().Value.RedeliveryLimit.Should().BePositive();
        services.GetRequiredService<IOptions<InboxCleanupServiceOptions<LocationDbContext>>>().Value.DuplicateDetectionWindow
            .Should().Be(TimeSpan.FromDays(1));
    }

    [Fact]
    public async Task BusHealthCheck_ShouldStayOutOfReadiness()
    {
        // The inbox and outbox keep messages while the broker is down, so the service stays ready.
        await using var provider = CreateServices().BuildServiceProvider();

        var registrations = provider.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations;

        registrations.Should().Contain(registration => registration.Tags.Contains("masstransit"))
            .And.NotContain(registration => registration.Tags.Contains("masstransit") && registration.Tags.Contains("ready"));
    }

    [Fact]
    public async Task EventBusRetryOptions_WithMinimumAboveMaximum_ShouldFailValidation()
    {
        await using var provider = CreateServices(values =>
        {
            values["EventBus:Retry:RedeliveryMinInterval"] = "01:00:00";
            values["EventBus:Retry:RedeliveryMaxInterval"] = "00:01:00";
        }).BuildServiceProvider();

        var act = () => _ = provider.GetRequiredService<IOptions<EventBusRetryOptions>>().Value;

        act.Should().Throw<OptionsValidationException>();
    }

    [Fact]
    public async Task GeocodingService_ShouldResolveToFallbackDecorator()
    {
        await using var provider = CreateServices().BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        scope.ServiceProvider.GetRequiredService<IGeocodingService>().Should().BeOfType<FallbackGeocodingDecorator>();
    }

    [Fact]
    public async Task WikidataOptions_WithPlaceholderUserAgent_ShouldFailValidation()
    {
        await using var provider = CreateServices(values =>
                values["Geocoding:Wikidata:UserAgent"] = "x (contact@example.com)")
            .BuildServiceProvider();

        var act = () => _ = provider.GetRequiredService<IOptions<WikidataOptions>>().Value;

        act.Should().Throw<OptionsValidationException>();
    }

    [Fact]
    public async Task WikidataOptions_WithMinRequestIntervalBelowOneSecond_ShouldFailValidation()
    {
        await using var provider = CreateServices(values =>
                values["Geocoding:Wikidata:MinRequestInterval"] = "00:00:00.5")
            .BuildServiceProvider();

        var act = () => _ = provider.GetRequiredService<IOptions<WikidataOptions>>().Value;

        act.Should().Throw<OptionsValidationException>();
    }

    [Fact]
    public async Task WikidataOptions_WithVenueTypeThatIsNotItemId_ShouldFailValidation()
    {
        await using var provider = CreateServices(values =>
                values["Geocoding:Wikidata:VenueTypes:0"] = "abc")
            .BuildServiceProvider();

        var act = () => _ = provider.GetRequiredService<IOptions<WikidataOptions>>().Value;

        act.Should().Throw<OptionsValidationException>().WithMessage("*VenueTypes*");
    }

    [Fact]
    public async Task WikidataOptions_WithInvalidLanguageCode_ShouldFailValidation()
    {
        await using var provider = CreateServices(values =>
                values["Geocoding:Wikidata:Languages:0"] = "english!")
            .BuildServiceProvider();

        var act = () => _ = provider.GetRequiredService<IOptions<WikidataOptions>>().Value;

        act.Should().Throw<OptionsValidationException>().WithMessage("*Languages*");
    }

    [Fact]
    public async Task WikidataOptions_WithConfiguredVenueType_ShouldReplaceDefaultVenueTypes()
    {
        await using var provider = CreateServices(values =>
                values["Geocoding:Wikidata:VenueTypes:0"] = "Q1")
            .BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<WikidataOptions>>().Value;

        options.VenueTypes.Should().Equal("Q1");
        options.EffectiveVenueTypes.Should().Equal("Q1");
    }

    [Fact]
    public async Task WikidataOptions_WhenNothingConfigured_ShouldUseDefaultLists()
    {
        await using var provider = CreateServices().BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<WikidataOptions>>().Value;

        options.VenueTypes.Should().BeNull();
        options.VenueKeywords.Should().BeNull();
        options.Languages.Should().BeNull();
        options.EffectiveVenueTypes.Should().Equal(WikidataOptions.DefaultVenueTypes);
        options.EffectiveVenueKeywords.Should().Equal(WikidataOptions.DefaultVenueKeywords);
        options.EffectiveLanguages.Should().Equal(WikidataOptions.DefaultLanguages);
    }

    [Fact]
    public async Task WikidataOptions_WithHttpBaseUrl_ShouldFailValidation()
    {
        await using var provider = CreateServices(values =>
                values["Geocoding:Wikidata:BaseUrl"] = "http://www.wikidata.org/w/")
            .BuildServiceProvider();

        var act = () => _ = provider.GetRequiredService<IOptions<WikidataOptions>>().Value;

        act.Should().Throw<OptionsValidationException>();
    }

    [Fact]
    public async Task WikidataClient_ShouldSendConfiguredUserAgent()
    {
        const string userAgent = "Sporeo-Tests/1.0 (wikidata-tests; contact@sporeo.app)";
        var sentUserAgents = new List<string>();
        var handler = new CapturingHandler(request =>
        {
            sentUserAgents.Add(request.Headers.UserAgent.ToString());
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(WikidataGeocodingServiceTests.SearchEmptyResponse)
            };
        });
        var services = CreateServices(values => values["Geocoding:Wikidata:UserAgent"] = userAgent);
        services.AddHttpClient<WikidataGeocodingService>().ConfigurePrimaryHttpMessageHandler(() => handler);
        await using var provider = services.BuildServiceProvider();

        var result = await provider.GetRequiredService<WikidataGeocodingService>()
            .GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");

        result.IsFailure.Should().BeTrue();
        handler.Requests.Should().NotBeEmpty();
        sentUserAgents.Should().OnlyContain(sent => sent == userAgent);
    }

    [Fact]
    public async Task GooglePlacesOptions_WithoutApiKey_ShouldFailValidation()
    {
        await using var provider = CreateServices(values => values.Remove("Search:Google:ApiKey"))
            .BuildServiceProvider();

        var act = () => _ = provider.GetRequiredService<IOptions<GooglePlacesOptions>>().Value;

        act.Should().Throw<OptionsValidationException>();
    }

    [Fact]
    public async Task PlacesClient_ShouldAddApiKeyHeaderBeforeSending()
    {
        string? apiKey = null;
        var handler = new CapturingHandler(request =>
        {
            apiKey = request.Headers.GetValues("X-Goog-Api-Key").Single();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(GooglePlacesSearchServiceTests.PlaceResponse)
            };
        });
        var services = CreateServices();
        services.AddHttpClient<ISearchService, GooglePlacesSearchService>().ConfigurePrimaryHttpMessageHandler(() => handler);
        await using var provider = services.BuildServiceProvider();

        var result = await provider.GetRequiredService<ISearchService>()
            .GetPlaceDetailsAsync("ChIJ0RhONcBEFkcRv4pHdrW2a7Q", "token-1", null);

        result.IsSuccess.Should().BeTrue();
        apiKey.Should().Be("places-test-key");
        handler.Requests.Should().ContainSingle()
            .Which.Uri.Query.Should().NotContain("key=");
    }

    [Fact]
    public async Task NominatimClient_WhenRateLimitedOnce_ShouldWaitRetryAfterAndRetry()
    {
        var responses = new Queue<HttpResponseMessage>([
            CreateTooManyRequests(),
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""[{"lat":"52.2297","lon":"21.0122"}]""")
            }
        ]);
        var handler = new CapturingHandler(_ => responses.Dequeue());

        var result = await GeocodeWithNominatimAsync(handler);

        result.IsSuccess.Should().BeTrue();
        handler.Requests.Count.Should().Be(2);
    }

    [Fact]
    public async Task NominatimClient_WhenStillRateLimitedAfterRetries_ShouldReturnRateLimited()
    {
        var handler = new CapturingHandler(_ => CreateTooManyRequests());

        var result = await GeocodeWithNominatimAsync(handler);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Geocoding.RateLimited");
        handler.Requests.Count.Should().Be(2);
    }

    [Fact]
    public async Task NominatimClient_WithServerError_ShouldNotRetry()
    {
        var handler = CapturingHandler.Status(HttpStatusCode.InternalServerError);

        var result = await GeocodeWithNominatimAsync(handler);

        result.Error.Code.Should().Be("Geocoding.HttpError");
        handler.Requests.Count.Should().Be(1);
    }

    [Fact]
    public async Task NominatimClient_WithParallelCalls_ShouldSendOneRequestAtATimeAtLeastOneSecondApart()
    {
        var handler = new ConcurrencyTrackingHandler(TimeSpan.FromMilliseconds(200));
        var services = CreateServices();
        services.AddHttpClient<NominatimGeocodingService>().ConfigurePrimaryHttpMessageHandler(() => handler);
        await using var provider = services.BuildServiceProvider();

        var results = await Task.WhenAll(
            provider.GetRequiredService<NominatimGeocodingService>()
                .GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland"),
            provider.GetRequiredService<NominatimGeocodingService>()
                .GetVenueLocationAsync("Stadion Miejski", null, "Wroclaw", "Poland"));

        results.Should().OnlyContain(result => result.IsSuccess);
        handler.MaxConcurrency.Should().Be(1);
        handler.StartTimes.Should().HaveCount(2);
        (handler.StartTimes[1] - handler.StartTimes[0]).Should().BeGreaterThanOrEqualTo(TimeSpan.FromMilliseconds(990));
    }

    [Fact]
    public async Task NominatimHealthCheck_ShouldQueryStatusEndpointWithConfiguredUserAgent()
    {
        string? userAgent = null;
        var handler = new CapturingHandler(request =>
        {
            userAgent = request.Headers.UserAgent.ToString();
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        var services = CreateServices();
        services.AddHttpClient(HttpEndpointHealthCheck.HttpClientName("nominatim"))
            .ConfigurePrimaryHttpMessageHandler(() => handler);
        await using var provider = services.BuildServiceProvider();

        var report = await provider.GetRequiredService<HealthCheckService>()
            .CheckHealthAsync(registration => registration.Name == "nominatim");

        var entry = report.Entries.Should().ContainKey("nominatim").WhoseValue;
        entry.Status.Should().Be(HealthStatus.Healthy);
        entry.Tags.Should().Contain("ready");
        handler.Requests.Should().ContainSingle()
            .Which.Uri.Should().Be(new Uri("https://nominatim.openstreetmap.org/status.php"));
        userAgent.Should().Be("Sporeo/1.0 (location-tests; contact@sporeo.app)");
    }

    private static async Task<Result<GeocodedLocation>> GeocodeWithNominatimAsync(HttpMessageHandler handler)
    {
        var services = CreateServices(values => values["Geocoding:Nominatim:RateLimitRetryCount"] = "1");
        services.AddHttpClient<NominatimGeocodingService>().ConfigurePrimaryHttpMessageHandler(() => handler);
        await using var provider = services.BuildServiceProvider();

        return await provider.GetRequiredService<NominatimGeocodingService>()
            .GetVenueLocationAsync("National Stadium", null, "Warsaw", "Poland");
    }

    private sealed class ConcurrencyTrackingHandler(TimeSpan responseDelay) : HttpMessageHandler
    {
        private int _inFlight;

        public int MaxConcurrency { get; private set; }

        public List<TimeSpan> StartTimes { get; } = [];

        private readonly long _createdAt = TimeProvider.System.GetTimestamp();

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var inFlight = Interlocked.Increment(ref _inFlight);
            lock (StartTimes)
            {
                StartTimes.Add(TimeProvider.System.GetElapsedTime(_createdAt));
                MaxConcurrency = Math.Max(MaxConcurrency, inFlight);
            }

            await Task.Delay(responseDelay, cancellationToken);
            Interlocked.Decrement(ref _inFlight);

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""[{"lat":"52.2297","lon":"21.0122"}]""")
            };
        }
    }

    private static HttpResponseMessage CreateTooManyRequests()
    {
        var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(1));

        return response;
    }

    private static IServiceCollection CreateServices(Action<Dictionary<string, string?>>? configure = null)
    {
        var values = new Dictionary<string, string?>
        {
            ["ConnectionStrings:location-db"] = "Host=127.0.0.1;Database=location;Username=postgres;Password=placeholder",
            ["ConnectionStrings:redis"] = "localhost:6379",
            ["ConnectionStrings:rabbitmq"] = "amqp://guest:guest@localhost:5672",
            ["Geocoding:Nominatim:BaseUrl"] = "https://nominatim.openstreetmap.org",
            ["Geocoding:Nominatim:UserAgent"] = "Sporeo/1.0 (location-tests; contact@sporeo.app)",
            ["Search:Google:ApiKey"] = "places-test-key"
        };

        configure?.Invoke(values);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services
            .AddBuildingBlocksCaching(configuration, "location-cache_")
            .AddInfrastructure(configuration)
            .AddEventBus(configuration);

        return services;
    }
}
