// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Sporeo.Fixtures.Api.Extensions;
using Sporeo.Testing.AspNetCore.ErrorCodes;

namespace Sporeo.Fixtures.Api.Tests.OpenApi;

/// <summary>
/// The OpenAPI document publishes the error codes of the Fixtures API and describes every error response with the
/// problem types of the service, whose code is typed with those codes.
/// </summary>
public sealed class OpenApiErrorCodeTests : IClassFixture<FixturesApiFactory>
{
    private readonly FixturesApiFactory _factory;

    public OpenApiErrorCodeTests(FixturesApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task OpenApiDocument_ShouldPublishTheErrorCodesOfTheService()
    {
        using var document = await GetErrorCodeDocumentAsync();

        ErrorCodeContract.ReadPublishedCodes(document, FixturesErrorCodes.Catalog)
            .Should().Equal(FixturesErrorCodes.Catalog.Codes);
    }

    [Fact]
    public async Task OpenApiDocument_ShouldDescribeEveryErrorWithTheProblemsOfTheService()
    {
        using var document = await GetErrorCodeDocumentAsync();

        ErrorCodeContract.FindErrorResponsesWithoutServiceProblem(document, FixturesErrorCodes.Catalog).Should().BeEmpty();
        var schemas = ErrorCodeContract.Schemas(document);
        schemas.TryGetProperty("ProblemDetails", out _).Should().BeFalse();
        schemas.TryGetProperty("HttpValidationProblemDetails", out _).Should().BeFalse();
    }

    [Theory]
    [InlineData("FixturesProblem")]
    [InlineData("FixturesValidationProblem")]
    [InlineData("FixturesFieldError")]
    public async Task OpenApiDocument_ShouldTypeTheCodeOfTheProblemsWithTheErrorCodes(string schemaName)
    {
        using var document = await GetErrorCodeDocumentAsync();

        ErrorCodeContract.Schemas(document).GetProperty(schemaName)
            .GetProperty("properties").GetProperty("code").GetProperty("$ref").GetString()
            .Should().Be("#/components/schemas/FixturesErrorCode");
    }

    private async Task<JsonDocument> GetErrorCodeDocumentAsync()
    {
        using var client = _factory
            .WithWebHostBuilder(builder => builder.UseSetting("ApiDocumentation:Enabled", "true"))
            .CreateClient();

        return JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));
    }
}
