// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Sporeo.Gateway.Tests.Infrastructure;

namespace Sporeo.Gateway.Tests.Observability;

public sealed class CorrelationIdTests(GatewayApiFactory factory) : IClassFixture<GatewayApiFactory>
{
    private const string Header = "X-Correlation-ID";
    private const string ClientTraceId = "0af7651916cd43dd8448eb211c80319c";

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task ResponseOfAService_ShouldCarryTheIdOfTheTraceTheServiceContinues()
    {
        using var response = await _client.GetAsync("/api/v1/sports");

        var correlationId = CorrelationIdOf(response);
        var echo = await response.Content.ReadFromJsonAsync<EchoResponse>();
        echo!.Headers["traceparent"].Should().StartWith($"00-{correlationId}-");
    }

    [Theory]
    [InlineData("/api/v1/unknown", HttpStatusCode.NotFound)]
    [InlineData("/api/v1/me/profile", HttpStatusCode.Unauthorized)]
    public async Task ErrorOfTheGateway_ShouldCarryTheCorrelationId(string path, HttpStatusCode status)
    {
        using var response = await _client.GetAsync(path);

        response.StatusCode.Should().Be(status);
        CorrelationIdOf(response);
    }

    [Fact]
    public async Task TraceContextOfTheClient_ShouldNeitherBeContinuedNorForwarded()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/leagues");
        request.Headers.Add("traceparent", $"00-{ClientTraceId}-b7ad6b7169203331-01");
        request.Headers.Add("tracestate", "vendor=client");
        request.Headers.Add("baggage", "user.id=alice");

        using var response = await _client.SendAsync(request);

        var correlationId = CorrelationIdOf(response);
        correlationId.Should().NotBe(ClientTraceId);
        var echo = await response.Content.ReadFromJsonAsync<EchoResponse>();
        echo!.Headers["traceparent"].Should().StartWith($"00-{correlationId}-");
        echo.Headers.Should().NotContainKey("tracestate");
        echo.Headers.Should().NotContainKey("baggage");
    }

    [Theory]
    [InlineData("support-ticket-42")]
    [InlineData("not validé")]
    public async Task CorrelationIdOfTheClient_ShouldNeitherReplaceTheTraceIdNorBeForwarded(string clientId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/venues");
        request.Headers.TryAddWithoutValidation(Header, clientId);

        using var response = await _client.SendAsync(request);

        CorrelationIdOf(response).Should().NotBe(clientId);
        var echo = await response.Content.ReadFromJsonAsync<EchoResponse>();
        echo!.Headers.Should().NotContainKey(Header);
    }

    [Fact]
    public async Task EachRequest_ShouldStartATraceOfItsOwn()
    {
        using var first = await _client.GetAsync("/api/v1/sports");
        using var second = await _client.GetAsync("/api/v1/sports");

        CorrelationIdOf(first).Should().NotBe(CorrelationIdOf(second));
    }

    private static string CorrelationIdOf(HttpResponseMessage response)
    {
        var correlationId = response.Headers.GetValues(Header).Should().ContainSingle().Subject;
        correlationId.Should().MatchRegex("^[0-9a-f]{32}$", "the correlation id is the id of the trace");

        return correlationId;
    }
}
