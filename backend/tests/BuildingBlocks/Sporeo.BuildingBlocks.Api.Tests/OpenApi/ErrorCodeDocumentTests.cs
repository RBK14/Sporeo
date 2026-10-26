using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Sporeo.BuildingBlocks.Api.OpenApi;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.BuildingBlocks.Api.Tests.OpenApi;

/// <summary>
/// The document publishes the error codes of the service as an enum and types the code of every problem with it.
/// </summary>
public sealed class ErrorCodeDocumentTests
{
    [Fact]
    public async Task Document_ShouldPublishTheCodesOfTheServiceWithTheSharedOnes()
    {
        using var document = await GetDocumentAsync();

        var schema = Schemas(document).GetProperty("TestErrorCode");

        schema.GetProperty("type").GetString().Should().Be("string");
        var codes = schema.GetProperty("enum").EnumerateArray().Select(code => code.GetString()).ToList();
        codes.Should().Contain([
            "Widget.NotFound",
            "Widget.Busy",
            ApiErrors.Auth.Unauthorized.Code,
            ApiErrors.Server.Unexpected.Code,
            Error.NullValue.Code,
            new ValidationError([]).Code
        ]);
        codes.Should().BeInAscendingOrder(StringComparer.Ordinal);
        schema.GetProperty("x-enumDescriptions").EnumerateArray().Select(description => description.GetString())
            .Should().HaveCount(codes.Count)
            .And.Contain(TestErrors.Widget.Busy.Message);
    }

    [Theory]
    [InlineData("TestProblem")]
    [InlineData("TestValidationProblem")]
    [InlineData("TestFieldError")]
    public async Task Document_ShouldTypeTheCodeOfEveryProblemWithTheEnum(string schemaName)
    {
        using var document = await GetDocumentAsync();

        Schemas(document).GetProperty(schemaName)
            .GetProperty("properties").GetProperty("code")
            .GetProperty("$ref").GetString()
            .Should().Be("#/components/schemas/TestErrorCode");
    }

    [Fact]
    public async Task ValidationProblem_ShouldKeyTheFieldErrorsByField()
    {
        using var document = await GetDocumentAsync();

        var errors = Schemas(document).GetProperty("TestValidationProblem").GetProperty("properties").GetProperty("errors");

        errors.GetProperty("additionalProperties").GetProperty("items").GetProperty("$ref").GetString()
            .Should().Be("#/components/schemas/TestFieldError");
    }

    [Fact]
    public async Task Document_ShouldNotDescribeTheFrameworkProblemTypes()
    {
        using var document = await GetDocumentAsync();

        var schemas = Schemas(document);

        schemas.TryGetProperty("ProblemDetails", out _).Should().BeFalse();
        schemas.TryGetProperty("HttpValidationProblemDetails", out _).Should().BeFalse();
    }

    [Fact]
    public async Task Operation_ShouldDescribeItsErrorsWithTheProblemsOfTheService()
    {
        using var document = await GetDocumentAsync();

        var responses = document.RootElement.GetProperty("paths").GetProperty("/widgets").GetProperty("post")
            .GetProperty("responses");

        ProblemReference(responses, "400").Should().Be("#/components/schemas/TestValidationProblem");
        ProblemReference(responses, "404").Should().Be("#/components/schemas/TestProblem");
    }

    [Fact]
    public async Task DocumentWithoutOperations_ShouldStillPublishTheProblemAndTheCodes()
    {
        using var document = await GetDocumentAsync(withOperations: false);

        var schemas = Schemas(document);
        schemas.GetProperty("TestErrorCode").GetProperty("enum").EnumerateArray().Should().NotBeEmpty();
        schemas.GetProperty("TestProblem").GetProperty("properties").GetProperty("code").GetProperty("$ref").GetString()
            .Should().Be("#/components/schemas/TestErrorCode");
    }

    private static string? ProblemReference(JsonElement responses, string status) =>
        responses.GetProperty(status).GetProperty("content").GetProperty("application/problem+json")
            .GetProperty("schema").GetProperty("$ref").GetString();

    private static JsonElement Schemas(JsonDocument document) =>
        document.RootElement.GetProperty("components").GetProperty("schemas");

    private static async Task<JsonDocument> GetDocumentAsync(bool withOperations = true)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Production
        });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ApiDocumentation:Enabled"] = "true",
            ["ApiDocumentation:Title"] = "Sporeo Test API",
            ["ApiDocumentation:Security:SchemeName"] = "BearerAuth",
            ["ApiDocumentation:Security:BearerFormat"] = "JWT"
        });

        builder.Services.AddOpenApiDocumentation(builder.Configuration)
            .AddOpenApi(
                OpenApiDocumentationExtensions.DocumentName,
                options => options.AddDocumentationTransformers(ErrorCodeCatalog.Create("Test", typeof(TestErrors))));

        await using var app = builder.Build();
        app.MapOpenApiDocumentation();
        if (withOperations)
        {
            app.MapPost("/widgets", () => Results.NoContent())
                .ProducesApiValidationProblem()
                .ProducesApiProblem(StatusCodes.Status404NotFound);
        }

        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        return JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));
    }

    private static class TestErrors
    {
        public static class Widget
        {
            public const string NotFoundCode = "Widget.NotFound";

            public static readonly Error Busy = new("Widget.Busy", "The widget is busy.");
        }
    }
}
