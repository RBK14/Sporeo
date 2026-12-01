// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Threading.RateLimiting;
using FluentAssertions;
using Sporeo.Location.Infrastructure.Http;

namespace Sporeo.Location.Infrastructure.Tests.Http;

public sealed class OutgoingRateLimitHandlerTests
{
    [Fact]
    public async Task OutgoingRateLimitHandler_WhenNoPermitAndNoQueue_ShouldReturn429WithoutSending()
    {
        using var rateLimiter = new TokenBucketRateLimiter(new TokenBucketRateLimiterOptions
        {
            TokenLimit = 2,
            TokensPerPeriod = 2,
            ReplenishmentPeriod = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
        var inner = CapturingHandler.Status(HttpStatusCode.OK);
        using var client = CreateClient(new OutgoingRateLimitHandler(rateLimiter), inner);

        var first = await client.GetAsync("resource");
        var second = await client.GetAsync("resource");
        var third = await client.GetAsync("resource");

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        second.StatusCode.Should().Be(HttpStatusCode.OK);
        third.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        inner.Requests.Count.Should().Be(2);
    }

    [Fact]
    public async Task OutgoingRateLimitHandler_WithQueue_ShouldWaitForReplenishedPermit()
    {
        using var rateLimiter = new TokenBucketRateLimiter(new TokenBucketRateLimiterOptions
        {
            TokenLimit = 1,
            TokensPerPeriod = 1,
            ReplenishmentPeriod = TimeSpan.FromMilliseconds(200),
            QueueLimit = 1
        });
        var inner = CapturingHandler.Status(HttpStatusCode.OK);
        using var client = CreateClient(new OutgoingRateLimitHandler(rateLimiter), inner);

        var responses = await Task.WhenAll(client.GetAsync("resource"), client.GetAsync("resource"));

        responses.Should().OnlyContain(response => response.StatusCode == HttpStatusCode.OK);
        inner.Requests.Count.Should().Be(2);
    }

    private static HttpClient CreateClient(DelegatingHandler handler, HttpMessageHandler inner)
    {
        handler.InnerHandler = inner;

        return new HttpClient(handler) { BaseAddress = new Uri("https://api.example.test/") };
    }
}
