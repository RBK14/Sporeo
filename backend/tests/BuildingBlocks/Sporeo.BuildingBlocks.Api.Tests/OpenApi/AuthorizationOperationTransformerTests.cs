// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Sporeo.BuildingBlocks.Api.Authentication;
using Sporeo.BuildingBlocks.Api.OpenApi;
using Sporeo.BuildingBlocks.Api.Problems;

namespace Sporeo.BuildingBlocks.Api.Tests.OpenApi;

public class AuthorizationOperationTransformerTests
{
    [Theory]
    [InlineData("/default-policy")]
    [InlineData("/named-policy")]
    [InlineData("/policy-builder")]
    [InlineData("/group/secured")]
    public async Task SecuredOperation_ShouldRequireBearerScheme_AndDescribeAuthErrors(string path)
    {
        var operation = await GetOperationAsync(path);

        operation.TryGetProperty("security", out var security).Should().BeTrue();
        security.EnumerateArray().Should().ContainSingle()
            .Which.TryGetProperty(OpenApiDocumentationExtensions.SecuritySchemeName, out _).Should().BeTrue();

        var responses = operation.GetProperty("responses");
        foreach (var status in new[] { "401", "403" })
        {
            responses.GetProperty(status)
                .GetProperty("content")
                .GetProperty("application/problem+json")
                .GetProperty("schema")
                .GetProperty("$ref").GetString()
                .Should().Be("#/components/schemas/TestProblem");
        }
    }

    [Fact]
    public async Task SecuredOperation_ShouldReferenceAProblemSchemaThatExists()
    {
        await using var app = await CreateHostAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var document = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));

        // No endpoint of the host declares a problem, so the schema exists only because the transformer adds it.
        document.RootElement.GetProperty("components").GetProperty("schemas")
            .TryGetProperty("TestProblem", out _).Should().BeTrue();
    }

    [Theory]
    [InlineData("/public")]
    [InlineData("/group/anonymous")]
    public async Task PublicOperation_ShouldNotRequireBearerScheme(string path)
    {
        var operation = await GetOperationAsync(path);

        operation.TryGetProperty("security", out _).Should().BeFalse();
        var responses = operation.GetProperty("responses");
        responses.TryGetProperty("401", out _).Should().BeFalse();
        responses.TryGetProperty("403", out _).Should().BeFalse();
    }

    private static async Task<JsonElement> GetOperationAsync(string path)
    {
        await using var app = await CreateHostAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var response = await client.GetAsync("/openapi/v1.json");
        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("paths").GetProperty(path).GetProperty("get").Clone();
    }

    private static async Task<WebApplication> CreateHostAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Production
        });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ApiDocumentation:Enabled"] = "true",
            ["ApiDocumentation:Title"] = "Sporeo Test API"
        });

        builder.Services.AddBuildingBlocksAuthorization();
        builder.Services.AddOpenApiDocumentation(builder.Configuration)
            .AddOpenApi(OpenApiDocumentationExtensions.DocumentName, options => options.AddDocumentationTransformers(ErrorCodeCatalog.Create("Test")));

        var app = builder.Build();
        app.MapOpenApiDocumentation();

        app.MapGet("/public", () => Results.NoContent());
        app.MapGet("/default-policy", () => Results.NoContent()).RequireAuthorization();
        app.MapGet("/named-policy", () => Results.NoContent()).RequireAuthorization(AuthorizationPolicies.Admin);
        app.MapGet("/policy-builder", () => Results.NoContent())
            .RequireAuthorization(policy => policy.RequireRole(AuthorizationPolicies.AdminRole));

        var group = app.MapGroup("/group").RequireAuthorization();
        group.MapGet("/secured", () => Results.NoContent());
        group.MapGet("/anonymous", () => Results.NoContent()).AllowAnonymous();

        await app.StartAsync();
        return app;
    }
}
