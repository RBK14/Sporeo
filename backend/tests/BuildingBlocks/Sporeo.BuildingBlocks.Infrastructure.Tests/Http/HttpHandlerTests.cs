// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using FluentAssertions;
using Sporeo.BuildingBlocks.Infrastructure.Http;
using Sporeo.BuildingBlocks.Infrastructure.Tests.Http;

namespace Sporeo.BuildingBlocks.Infrastructure.Tests.Http;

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

    [Fact]
    public async Task ApiKeyHandler_WithPathPlaceholder_ShouldReplaceThePlaceholderOfTheRequestOnly()
    {
        var inner = RecordingHandler.Status(HttpStatusCode.OK);
        var handler = new ApiKeyHandler(() => "super-secret-key", ApiKeyPlacement.PathPlaceholder(), "TheSportsDB")
        {
            InnerHandler = inner
        };
        using var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://www.thesportsdb.com/api/v1/json/[API_KEY]/")
        };

        await client.GetAsync("eventspastleague.php?id=4328");

        inner.RequestUris[0].ToString().Should().Contain("super-secret-key/").And.NotContain("[API_KEY]");
        // The key goes into the request only, so the client keeps the placeholder and never holds the key itself.
        client.BaseAddress!.AbsoluteUri.Should().Contain("[API_KEY]").And.NotContain("super-secret-key");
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

    private static HttpClient CreateClient(DelegatingHandler handler, HttpMessageHandler inner)
    {
        handler.InnerHandler = inner;

        return new HttpClient(handler) { BaseAddress = new Uri("https://api.example.test/") };
    }
}
