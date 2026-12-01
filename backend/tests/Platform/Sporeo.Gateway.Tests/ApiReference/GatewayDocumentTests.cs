// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Text.Json;
using FluentAssertions;
using Sporeo.Gateway.Errors;
using Sporeo.Gateway.Tests.Infrastructure;

namespace Sporeo.Gateway.Tests.ApiReference;

/// <summary>
/// The gateway publishes its own document with the problem it answers itself and its error codes, so clients get the
/// types of the codes of the gateway like those of the services.
/// </summary>
// The factory runs in Development, where the reference is exposed by default.
public sealed class GatewayDocumentTests(GatewayApiFactory factory) : IClassFixture<GatewayApiFactory>
{
    private const string Path = "/openapi/gateway.json";

    [Fact]
    public async Task Document_ShouldBeServedByTheGatewayWithoutReachingAnyService()
    {
        using var response = await factory.CreateClient().GetAsync(Path);

        response.EnsureSuccessStatusCode();
        factory.ReceivedRequests.Should().NotContain(request => request.Path == Path);
    }

    [Fact]
    public async Task Document_ShouldDescribeNoOperations()
    {
        using var document = await GetDocumentAsync();

        document.RootElement.GetProperty("info").GetProperty("title").GetString().Should().Be("Sporeo Gateway");
        document.RootElement.TryGetProperty("paths", out var paths);
        (paths.ValueKind == JsonValueKind.Undefined || !paths.EnumerateObject().Any()).Should().BeTrue();
    }

    [Fact]
    public async Task Document_ShouldPublishTheCodesOfTheGateway()
    {
        using var document = await GetDocumentAsync();

        Schemas(document).GetProperty("GatewayErrorCode").GetProperty("enum").EnumerateArray()
            .Select(code => code.GetString())
            .Should().Equal(GatewayErrors.Catalog.Codes)
            .And.Contain([
                GatewayErrors.Gateway.RouteNotFound.Code,
                GatewayErrors.Gateway.Timeout.Code,
                GatewayErrors.Gateway.ServiceUnavailable.Code,
                GatewayErrors.RateLimit.Exceeded.Code,
                "Auth.Unauthorized"
            ]);
    }

    [Fact]
    public async Task Problem_ShouldTypeItsCodeWithTheCodesOfTheGateway()
    {
        using var document = await GetDocumentAsync();

        Schemas(document).GetProperty("GatewayProblem").GetProperty("properties").GetProperty("code")
            .GetProperty("$ref").GetString()
            .Should().Be("#/components/schemas/GatewayErrorCode");
    }

    private async Task<JsonDocument> GetDocumentAsync() =>
        JsonDocument.Parse(await factory.CreateClient().GetStringAsync(Path));

    private static JsonElement Schemas(JsonDocument document) =>
        document.RootElement.GetProperty("components").GetProperty("schemas");
}
