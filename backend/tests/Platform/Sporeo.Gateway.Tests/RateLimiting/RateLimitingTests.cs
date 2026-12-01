// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Http.Headers;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Sporeo.Gateway.RateLimiting;
using Sporeo.Gateway.Tests.Infrastructure;
using Sporeo.Testing.AspNetCore;

namespace Sporeo.Gateway.Tests.RateLimiting;

public sealed class RateLimitingTests(RateLimitingTests.SmallLimitGatewayFactory factory)
    : IClassFixture<RateLimitingTests.SmallLimitGatewayFactory>
{
    private const int PermitLimit = 3;
    private const string WebApp = "http://localhost:5173";

    // The limiter keeps its counters for the whole fixture, so each test sends from addresses of its own.
    private static int _lastAddress;

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task ClientOverTheLimit_ShouldGetTooManyRequestsWithRetryAfterWithoutReachingAnyService()
    {
        var address = NewAddress();
        await UseUpTheLimitAsync(address);
        var path = $"/api/v1/leagues/{Guid.NewGuid()}";

        using var response = await _client.SendAsync(Get(path, address));

        await response.ShouldBeProblemAsync(HttpStatusCode.TooManyRequests, "RateLimit.Exceeded");
        // The window of one hour is one segment, whose permits come back once it has passed.
        response.Headers.RetryAfter!.Delta.Should().Be(TimeSpan.FromHours(1));
        factory.ReceivedRequests.Should().NotContain(request => request.Path == path);
    }

    [Fact]
    public async Task ClientsWithDifferentAddresses_ShouldHaveSeparateLimits()
    {
        var address = NewAddress();
        await UseUpTheLimitAsync(address);

        using var response = await _client.SendAsync(Get("/api/v1/sports", NewAddress()));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ClientsInOneIpv6Network_ShouldShareALimit()
    {
        // An IPv6 client may send each request from another address of its /64 network.
        var network = NewIpv6Network();
        await UseUpTheLimitAsync($"{network}::1");

        using var response = await _client.SendAsync(Get("/api/v1/sports", $"{network}:ffff:ffff:ffff:ffff"));

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task ClientsInDifferentIpv6Networks_ShouldHaveSeparateLimits()
    {
        await UseUpTheLimitAsync($"{NewIpv6Network()}::1");

        using var response = await _client.SendAsync(Get("/api/v1/sports", $"{NewIpv6Network()}::1"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task UsersBehindOneAddress_ShouldHaveLimitsOfTheirOwn()
    {
        // Carrier-grade NAT: many signed-in users share one address.
        var address = NewAddress();
        var user = factory.Tokens.User();
        await UseUpTheLimitAsync(address, user);

        using var sameUser = await _client.SendAsync(Get("/api/v1/sports", address, user));
        using var otherUser = await _client.SendAsync(Get("/api/v1/sports", address, factory.Tokens.User()));
        using var anonymous = await _client.SendAsync(Get("/api/v1/sports", address));

        sameUser.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        otherUser.StatusCode.Should().Be(HttpStatusCode.OK);
        anonymous.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task RequestsWithAnInvalidToken_ShouldCountAgainstTheAddress()
    {
        // Otherwise a client would escape the limit by sending a new made-up token with each request.
        var address = NewAddress();
        var invalid = factory.Tokens.Create(["User"], audience: "another-api");
        await UseUpTheLimitAsync(address, invalid);

        using var response = await _client.SendAsync(Get("/api/v1/sports", address));

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Theory]
    [InlineData("POST", "/connect/revoke")]
    [InlineData("GET", "/unknown/path")]
    [InlineData("GET", "/api/v1/admin/sports")]
    public async Task EveryRequest_ShouldCountAgainstTheLimit_EvenWithoutALimitOfTheServiceOrARoute(
        string method,
        string path)
    {
        // /connect/revoke has no limit in Identity; the 404 of an unknown path and the 401 of a protected route
        // without a token come from the gateway itself.
        var address = NewAddress();

        for (var i = 0; i < PermitLimit; i++)
        {
            using var allowed = await _client.SendAsync(Request(new HttpMethod(method), path, address));
            allowed.StatusCode.Should().NotBe(HttpStatusCode.TooManyRequests);
        }

        using var response = await _client.SendAsync(Request(new HttpMethod(method), path, address));

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Theory]
    [InlineData("/health")]
    [InlineData("/alive")]
    public async Task HealthEndpoint_ShouldNotBeLimited(string path)
    {
        var address = NewAddress();
        await UseUpTheLimitAsync(address);

        using var response = await _client.SendAsync(Get(path, address));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Preflight_ShouldBeAnswered_WhenTheLimitIsUsedUp()
    {
        var address = NewAddress();
        await UseUpTheLimitAsync(address);
        using var preflight = Request(HttpMethod.Options, "/api/v1/me/profile", address);
        preflight.Headers.Add("Origin", WebApp);
        preflight.Headers.Add("Access-Control-Request-Method", "PUT");

        using var response = await _client.SendAsync(preflight);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task RejectionOfTheWebApp_ShouldCarryTheCorsHeaders_SoTheWebAppCanReadRetryAfter()
    {
        var address = NewAddress();
        await UseUpTheLimitAsync(address);
        using var request = Get("/api/v1/sports", address);
        request.Headers.Add("Origin", WebApp);

        using var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        response.Headers.GetValues("Access-Control-Allow-Origin").Should().Equal(WebApp);
        response.Headers.GetValues("Access-Control-Expose-Headers").Should().Contain("Retry-After,Location,X-Correlation-ID");
    }

    [Fact]
    public async Task Rejection_ShouldHaveNoProblemDetails_WhenTheClientAcceptsNoJson()
    {
        var address = NewAddress();
        await UseUpTheLimitAsync(address);
        using var request = Get("/api/v1/sports", address);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/plain"));

        using var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        response.Content.Headers.ContentType!.MediaType.Should().Be("text/plain");
        response.Headers.RetryAfter.Should().NotBeNull();
    }

    [Theory]
    [InlineData("Anonymous", "PermitLimit", "0")]
    [InlineData("Anonymous", "Window", "00:00:00")]
    [InlineData("Anonymous", "SegmentsPerWindow", "0")]
    [InlineData("Authenticated", "PermitLimit", "10001")]
    [InlineData("Authenticated", "Window", "00:00:00")]
    [InlineData("Authenticated", "SegmentsPerWindow", "101")]
    public void InvalidLimit_ShouldStopTheGateway(string limit, string key, string value)
    {
        using var invalid = new ConfiguredGatewayApiFactory(new Dictionary<string, string>
        {
            [$"RateLimiting:{limit}:{key}"] = value
        });

        var start = () => invalid.Services;

        start.Should().Throw<OptionsValidationException>()
            .Which.OptionsType.Should().Be<GatewayRateLimitOptions>();
    }

    private static string NewAddress()
    {
        var next = Interlocked.Increment(ref _lastAddress);

        return $"10.20.{next / 250}.{next % 250 + 1}";
    }

    // The first four groups of an address: a /64 network of its own.
    private static string NewIpv6Network() =>
        $"2001:db8:20:{Interlocked.Increment(ref _lastAddress):x}";

    private async Task UseUpTheLimitAsync(string address, string? token = null)
    {
        for (var i = 0; i < PermitLimit; i++)
        {
            using var response = await _client.SendAsync(Get("/api/v1/sports", address, token));
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }
    }

    private static HttpRequestMessage Get(string path, string address, string? token = null)
    {
        var request = Request(HttpMethod.Get, path, address);

        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return request;
    }

    private static HttpRequestMessage Request(HttpMethod method, string path, string address) =>
        new HttpRequestMessage(method, path).From(address);

    public sealed class SmallLimitGatewayFactory : GatewayApiFactory
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["RateLimiting:Anonymous:PermitLimit"] = PermitLimit.ToString(),
            ["RateLimiting:Anonymous:Window"] = "01:00:00",
            ["RateLimiting:Anonymous:SegmentsPerWindow"] = "1",
            ["RateLimiting:Authenticated:PermitLimit"] = PermitLimit.ToString(),
            ["RateLimiting:Authenticated:Window"] = "01:00:00",
            ["RateLimiting:Authenticated:SegmentsPerWindow"] = "1",
            ["Cors:AllowedOrigins:0"] = WebApp
        };
    }
}
