// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;

namespace Sporeo.Fixtures.Api.Tests.OpenApi;

/// <summary>
/// The OpenAPI document, which the web client is generated from, marks the administration operations as secured with
/// the bearer token and leaves the public operations open.
/// </summary>
public sealed class OpenApiSecurityTests : IClassFixture<FixturesApiFactory>
{
    private const string SchemeName = "BearerAuth";

    private readonly FixturesApiFactory _factory;

    public OpenApiSecurityTests(FixturesApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task AdminOperations_ShouldRequireTheBearerScheme_AndPublicOperationsShouldNot()
    {
        using var document = await GetDocumentAsync();

        var operations = document.RootElement.GetProperty("paths").EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject()
                .Select(operation => (Path: path.Name, Method: operation.Name, Operation: operation.Value)))
            .ToList();
        var admin = operations.Where(operation => operation.Path.StartsWith("/api/v1/admin/", StringComparison.Ordinal)).ToList();
        var open = operations.Except(admin).ToList();

        admin.Should().NotBeEmpty();
        admin.Should().AllSatisfy(operation =>
        {
            var because = $"{operation.Method} {operation.Path}";
            operation.Operation.GetProperty("security").EnumerateArray()
                .Select(requirement => requirement.EnumerateObject().Select(scheme => scheme.Name))
                .SelectMany(schemes => schemes)
                .Should().Contain(SchemeName, because);
            var responses = operation.Operation.GetProperty("responses");
            responses.TryGetProperty("401", out _).Should().BeTrue(because);
            responses.TryGetProperty("403", out _).Should().BeTrue(because);
        });

        open.Should().NotBeEmpty();
        open.Should().AllSatisfy(operation =>
            operation.Operation.TryGetProperty("security", out _).Should().BeFalse($"{operation.Method} {operation.Path}"));
    }

    private async Task<JsonDocument> GetDocumentAsync()
    {
        using var client = _factory
            .WithWebHostBuilder(builder => builder.UseSetting("ApiDocumentation:Enabled", "true"))
            .CreateClient();

        using var response = await client.GetAsync("/openapi/v1.json");
        response.EnsureSuccessStatusCode();

        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }
}
