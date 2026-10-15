using System.Net;
using System.Threading.RateLimiting;
using FluentAssertions;
using Sporeo.BuildingBlocks.Infrastructure.Http;
using Sporeo.Location.Infrastructure.Tests.Geocoding;

namespace Sporeo.Location.Infrastructure.Tests.Http;

public sealed class HttpHandlerTests
{
    [Fact]
    public async Task ApiKeyHandler_WithQueryParameter_ShouldAppendEscapedKey()
    {
        var inner = RecordingHandler.Status(HttpStatusCode.OK);
        using var client = CreateClient(
            new ApiKeyHandler(() => "secret/key+1", ApiKeyPlacement.QueryParameter("key"), "Google Geocoding"),
            inner);

        await client.GetAsync("geocode/json?address=warsaw");

        inner.RequestUris[0].Query.Should().Be("?address=warsaw&key=secret%2Fkey%2B1");
    }

    [Fact]
    public async Task ApiKeyHandler_WithQueryParameter_ShouldReplaceExistingValue()
    {
        var inner = RecordingHandler.Status(HttpStatusCode.OK);
        using var client = CreateClient(
            new ApiKeyHandler(() => "secret", ApiKeyPlacement.QueryParameter("key"), "Google Geocoding"),
            inner);

        await client.GetAsync("geocode/json?key=[API_KEY]&address=warsaw");

        inner.RequestUris[0].Query.Should().Be("?address=warsaw&key=secret");
    }

    [Fact]
    public async Task ApiKeyHandler_WithHeader_ShouldSetHeader()
    {
        HttpRequestMessage? captured = null;
        var inner = new RecordingHandler(request =>
        {
            captured = request;
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        using var client = CreateClient(
            new ApiKeyHandler(() => "secret", ApiKeyPlacement.Header("X-Api-Key"), "Provider"),
            inner);

        await client.GetAsync("resource");

        captured!.Headers.GetValues("X-Api-Key").Should().ContainSingle().Which.Should().Be("secret");
        captured.RequestUri!.Query.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task ApiKeyHandler_WithoutKey_ShouldThrowWithoutSending(string? apiKey)
    {
        var inner = RecordingHandler.Status(HttpStatusCode.OK);
        using var client = CreateClient(
            new ApiKeyHandler(() => apiKey, ApiKeyPlacement.QueryParameter("key"), "Google Geocoding"),
            inner);

        var act = () => client.GetAsync("geocode/json");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Google Geocoding API key is not configured.");
        inner.CallCount.Should().Be(0);
    }

    [Fact]
    public async Task RateLimitingHandler_WhenNoPermitAndNoQueue_ShouldReturn429WithoutSending()
    {
        using var rateLimiter = new TokenBucketRateLimiter(new TokenBucketRateLimiterOptions
        {
            TokenLimit = 2,
            TokensPerPeriod = 2,
            ReplenishmentPeriod = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
        var inner = RecordingHandler.Status(HttpStatusCode.OK);
        using var client = CreateClient(new RateLimitingHandler(rateLimiter), inner);

        var first = await client.GetAsync("resource");
        var second = await client.GetAsync("resource");
        var third = await client.GetAsync("resource");

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        second.StatusCode.Should().Be(HttpStatusCode.OK);
        third.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        inner.CallCount.Should().Be(2);
    }

    [Fact]
    public async Task RateLimitingHandler_WithQueue_ShouldWaitForReplenishedPermit()
    {
        using var rateLimiter = new TokenBucketRateLimiter(new TokenBucketRateLimiterOptions
        {
            TokenLimit = 1,
            TokensPerPeriod = 1,
            ReplenishmentPeriod = TimeSpan.FromMilliseconds(200),
            QueueLimit = 1
        });
        var inner = RecordingHandler.Status(HttpStatusCode.OK);
        using var client = CreateClient(new RateLimitingHandler(rateLimiter), inner);

        var responses = await Task.WhenAll(client.GetAsync("resource"), client.GetAsync("resource"));

        responses.Should().OnlyContain(response => response.StatusCode == HttpStatusCode.OK);
        inner.CallCount.Should().Be(2);
    }

    private static HttpClient CreateClient(DelegatingHandler handler, HttpMessageHandler inner)
    {
        handler.InnerHandler = inner;

        return new HttpClient(handler) { BaseAddress = new Uri("https://api.example.test/") };
    }
}
