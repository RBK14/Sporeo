// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;

namespace Sporeo.Identity.Api.Tests.Cors;

// Browsers reach the backend only through the gateway, which alone answers CORS, also in Development.
public sealed class NoCorsTests(IdentityApiFactory factory) : IClassFixture<IdentityApiFactory>
{
    [Theory]
    [InlineData("GET")]
    [InlineData("OPTIONS")]
    public async Task RequestFromABrowser_ShouldGetNoCorsHeaders(string method)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), "/alive");
        request.Headers.Add("Origin", "http://localhost:5173");
        request.Headers.Add("Access-Control-Request-Method", "GET");

        using var response = await factory.CreateClient().SendAsync(request);

        response.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }
}
