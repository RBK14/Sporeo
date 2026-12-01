// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Sporeo.Identity.Api.Tests.Infrastructure;
using Sporeo.Identity.Contracts.Accounts;
using Sporeo.Testing.AspNetCore;

namespace Sporeo.Identity.Api.Tests.Endpoints;

[Collection(IdentityPostgresCollection.Name)]
public sealed class ForwardedHeadersRateLimitingTests(ForwardedHeadersRateLimitingTests.BehindGatewayApiFactory factory)
    : IClassFixture<ForwardedHeadersRateLimitingTests.BehindGatewayApiFactory>
{
    private const string Gateway = "10.0.0.4";

    // One test, because the partitions of the factory are shared: a second test would start with spent permits.
    [Fact]
    public async Task Register_ShouldBeLimitedPerClientBehindTheTrustedProxyOnly()
    {
        var client = factory.CreateClient();

        // Behind the gateway every client gets its own limit.
        (await RegisterAsync(client, Gateway, forwardedFor: "203.0.113.1")).Should().Be(HttpStatusCode.Created);
        (await RegisterAsync(client, Gateway, forwardedFor: "203.0.113.1")).Should().Be(HttpStatusCode.TooManyRequests);
        (await RegisterAsync(client, Gateway, forwardedFor: "203.0.113.2")).Should().Be(HttpStatusCode.Created);

        // A sender that is not a trusted proxy cannot pick another address with the header.
        (await RegisterAsync(client, "198.51.100.7", forwardedFor: "203.0.113.3")).Should().Be(HttpStatusCode.Created);
        (await RegisterAsync(client, "198.51.100.7", forwardedFor: "203.0.113.4")).Should().Be(HttpStatusCode.TooManyRequests);
    }

    private static async Task<HttpStatusCode> RegisterAsync(HttpClient client, string sender, string forwardedFor)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/register")
        {
            Content = JsonContent.Create(
                new RegisterUserRequest($"player-{Guid.NewGuid():N}@sporeo.local", "Player123", "Player"))
        }.From(sender);
        request.Headers.Add("X-Forwarded-For", forwardedFor);

        using var response = await client.SendAsync(request);

        return response.StatusCode;
    }

    public sealed class BehindGatewayApiFactory : IdentityTokenApiFactory
    {
        protected override string DatabaseName => "Sporeo_Identity_ForwardedHeaders_Tests";

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["Identity:RateLimiting:Register:PermitLimit"] = "1",
            ["Identity:RateLimiting:Register:Window"] = "00:10:00",
            ["ForwardedHeaders:KnownProxies:0"] = Gateway
        };
    }
}
