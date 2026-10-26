using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Sporeo.Location.Api.Extensions;
using Sporeo.Testing.AspNetCore.ErrorCodes;

namespace Sporeo.Location.Api.Tests.OpenApi;

public sealed class OpenApiDocumentTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public OpenApiDocumentTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Development);
            builder.UseSetting("ConnectionStrings:location-db", "Server=127.0.0.1,1433;Database=Location;User ID=sa;Password=placeholder;TrustServerCertificate=true");
            builder.UseSetting("ConnectionStrings:redis", "localhost:6379");
            builder.UseSetting("ConnectionStrings:rabbitmq", "amqp://guest:guest@localhost:5672");
            builder.UseSetting("Geocoding:Google:ApiKey", "google-test-key");
            builder.UseSetting("Search:Google:ApiKey", "places-test-key");

            // The bus is not needed by the documentation and must not try to reach RabbitMQ.
            builder.ConfigureTestServices(services => services.RemoveAll<IHostedService>());
        });
    }

    [Fact]
    public async Task OpenApiDocument_ShouldDescribeLocationApi()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/openapi/v1.json");

        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        root.GetProperty("info").GetProperty("title").GetString().Should().Be("Sporeo Location API");
        root.GetProperty("paths").TryGetProperty("/api/v1/locations/autocomplete", out _).Should().BeTrue();
        root.GetProperty("paths").TryGetProperty("/api/v1/locations/{placeId}", out _).Should().BeTrue();
    }

    [Fact]
    public async Task OpenApiDocument_ShouldIncludeXmlCommentsOfContracts()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/openapi/v1.json");

        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var suggestion = document.RootElement
            .GetProperty("components")
            .GetProperty("schemas")
            .GetProperty("LocationSuggestionResponse");
        suggestion.GetProperty("description").GetString()
            .Should().Be("A city or region suggested for the text typed by the user.");
        suggestion.GetProperty("properties").GetProperty("placeId").GetProperty("description").GetString()
            .Should().Be("The provider place identifier, used to get the location details.");
    }

    [Fact]
    public async Task ScalarReference_ShouldNotBeServed()
    {
        // The Scalar reference lives in the gateway; the service serves only its document.
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/scalar/v1");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task OpenApiDocument_ShouldPublishTheErrorCodesOfTheService()
    {
        using var document = await GetErrorCodeDocumentAsync();

        ErrorCodeContract.ReadPublishedCodes(document, LocationErrorCodes.Catalog)
            .Should().Equal(LocationErrorCodes.Catalog.Codes);
    }

    [Fact]
    public async Task OpenApiDocument_ShouldDescribeEveryErrorWithTheProblemsOfTheService()
    {
        using var document = await GetErrorCodeDocumentAsync();

        ErrorCodeContract.FindErrorResponsesWithoutServiceProblem(document, LocationErrorCodes.Catalog).Should().BeEmpty();
        var schemas = ErrorCodeContract.Schemas(document);
        schemas.TryGetProperty("ProblemDetails", out _).Should().BeFalse();
        schemas.TryGetProperty("HttpValidationProblemDetails", out _).Should().BeFalse();
    }

    [Theory]
    [InlineData("LocationProblem")]
    [InlineData("LocationValidationProblem")]
    [InlineData("LocationFieldError")]
    public async Task OpenApiDocument_ShouldTypeTheCodeOfTheProblemsWithTheErrorCodes(string schemaName)
    {
        using var document = await GetErrorCodeDocumentAsync();

        ErrorCodeContract.Schemas(document).GetProperty(schemaName)
            .GetProperty("properties").GetProperty("code").GetProperty("$ref").GetString()
            .Should().Be("#/components/schemas/LocationErrorCode");
    }

    private async Task<JsonDocument> GetErrorCodeDocumentAsync() =>
        JsonDocument.Parse(await _factory.CreateClient().GetStringAsync("/openapi/v1.json"));
}
