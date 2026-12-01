// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Sporeo.Gateway.Limits;
using Sporeo.Gateway.Tests.Infrastructure;

namespace Sporeo.Gateway.Tests.Limits;

/// <summary>
/// The gateway runs on Kestrel here, not on the in-memory test server: a chunked body declares no length, so only
/// the server can cut it off, and the in-memory test server enforces no limit.
/// </summary>
public sealed class RequestLimitsTests(RequestLimitsTests.KestrelGatewayFactory factory)
    : IClassFixture<RequestLimitsTests.KestrelGatewayFactory>
{
    private const int MaxRequestBodySize = 1024;
    private const string FormContentType = "application/x-www-form-urlencoded";

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task BodyWithinTheLimit_ShouldReachTheService()
    {
        var body = new string('a', MaxRequestBodySize);

        using var response = await _client.PostAsync("/connect/token", new StringContent(body));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var echo = await response.Content.ReadFromJsonAsync<EchoResponse>();
        echo!.Body.Should().Be(body);
    }

    [Fact]
    public async Task BodyOverTheLimit_ShouldReturnPayloadTooLargeFromTheGatewayWithoutReachingAnyService()
    {
        var body = $"grant_type=password&username={new string('a', MaxRequestBodySize)}";
        using var content = new StringContent(body, MediaTypeHeaderValue.Parse(FormContentType));

        using var response = await _client.PostAsync("/api/v1/auth/register", content);

        await response.ShouldBeProblemAsync(HttpStatusCode.RequestEntityTooLarge, "Gateway.PayloadTooLarge");
        factory.ReceivedRequests.Should().NotContain(request => request.Path == "/api/v1/auth/register");
    }

    [Fact]
    public async Task BodyOverTheLimit_ShouldReturnPayloadTooLargeWithoutProblemDetails_WhenTheClientAcceptsNoJson()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/register")
        {
            Content = new StringContent(new string('a', MaxRequestBodySize + 1))
        };
        request.Headers.Add("Accept", "text/plain");

        using var response = await _client.SendAsync(request);

        // The status code pages then describe it in plain text, like the 404 of an unknown path.
        response.StatusCode.Should().Be(HttpStatusCode.RequestEntityTooLarge);
        response.Content.Headers.ContentType!.MediaType.Should().Be("text/plain");
    }

    [Fact]
    public async Task ChunkedBodyOverTheLimit_ShouldBeRefusedWithProblemDetails()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/register")
        {
            Content = new StringContent(new string('a', MaxRequestBodySize * 4))
        };
        request.Headers.TransferEncodingChunked = true;

        using var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.RequestEntityTooLarge);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem!.Status.Should().Be((int)HttpStatusCode.RequestEntityTooLarge);
    }

    [Theory]
    [InlineData("Limits:RequestTimeout", "00:00:00")]
    [InlineData("Limits:RequestTimeout", "00:01:41")]
    [InlineData("Limits:MaxRequestBodySize", "0")]
    public void InvalidLimit_ShouldStopTheGateway(string key, string value)
    {
        using var invalid = new ConfiguredGatewayApiFactory(new Dictionary<string, string> { [key] = value });

        var start = () => invalid.Services;

        start.Should().Throw<OptionsValidationException>()
            .Which.OptionsType.Should().Be<RequestLimitsOptions>();
    }

    public sealed class KestrelGatewayFactory : GatewayApiFactory
    {
        public KestrelGatewayFactory() => UseKestrel(0);

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["Limits:MaxRequestBodySize"] = MaxRequestBodySize.ToString()
        };
    }
}
