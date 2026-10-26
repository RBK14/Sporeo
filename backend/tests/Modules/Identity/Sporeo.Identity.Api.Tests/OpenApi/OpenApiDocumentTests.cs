using System.Text.Json;
using FluentAssertions;
using Sporeo.Identity.Api.Extensions;
using Sporeo.Testing.AspNetCore.ErrorCodes;

namespace Sporeo.Identity.Api.Tests.OpenApi;

public sealed class OpenApiDocumentTests(IdentityApiFactory factory) : IClassFixture<IdentityApiFactory>
{
    [Fact]
    public async Task OpenApiDocument_ShouldDescribeIdentityApi()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/openapi/v1.json");

        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("info").GetProperty("title").GetString().Should().Be("Sporeo Identity API");
    }

    [Fact]
    public async Task OpenApiDocument_ShouldLeaveOutOAuthEndpoints()
    {
        var client = factory.CreateClient();

        using var document = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));

        // The schema of their errors is described (IdentityOAuthError), the operations are not.
        document.RootElement.GetProperty("paths").EnumerateObject().Select(path => path.Name)
            .Should().NotContain(path => path.StartsWith("/connect/", StringComparison.Ordinal));
    }

    [Fact]
    public async Task OpenApiDocument_ShouldDescribeRegistrationWithoutSecurity()
    {
        var client = factory.CreateClient();

        using var document = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));

        var operation = document.RootElement
            .GetProperty("paths")
            .GetProperty("/api/v1/auth/register")
            .GetProperty("post");
        operation.GetProperty("operationId").GetString().Should().Be("RegisterUser");
        operation.TryGetProperty("security", out _).Should().BeFalse();
        operation.GetProperty("responses").EnumerateObject().Select(response => response.Name)
            .Should().Contain(["201", "400", "409", "429"]);
    }

    [Theory]
    [InlineData("/api/v1/auth/forgot-password", "RequestPasswordReset", new[] { "202", "400", "429" })]
    [InlineData("/api/v1/auth/reset-password", "ResetPassword", new[] { "204", "400", "429" })]
    [InlineData("/api/v1/auth/confirm-email", "ConfirmEmail", new[] { "204", "400", "429" })]
    [InlineData("/api/v1/auth/resend-confirmation", "ResendEmailConfirmation", new[] { "202", "400", "429" })]
    public async Task OpenApiDocument_ShouldDescribeTheEmailLinkEndpointsWithoutSecurity(
        string path,
        string operationId,
        string[] statuses)
    {
        var client = factory.CreateClient();

        using var document = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));

        var operation = document.RootElement.GetProperty("paths").GetProperty(path).GetProperty("post");
        operation.GetProperty("operationId").GetString().Should().Be(operationId);
        operation.TryGetProperty("security", out _).Should().BeFalse();
        operation.GetProperty("responses").EnumerateObject().Select(response => response.Name)
            .Should().Contain(statuses);
    }

    [Theory]
    [InlineData("get", "GetUserProfile", new[] { "200", "401", "404" })]
    [InlineData("put", "UpdateUserProfile", new[] { "200", "400", "401", "404" })]
    public async Task OpenApiDocument_ShouldRequireBearerForProfile(string method, string operationId, string[] statuses)
    {
        var client = factory.CreateClient();

        using var document = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));

        var operation = document.RootElement
            .GetProperty("paths")
            .GetProperty("/api/v1/me/profile")
            .GetProperty(method);
        operation.GetProperty("operationId").GetString().Should().Be(operationId);
        operation.GetProperty("security").EnumerateArray()
            .Should().ContainSingle()
            .Which.TryGetProperty("BearerAuth", out _).Should().BeTrue();
        operation.GetProperty("responses").EnumerateObject().Select(response => response.Name)
            .Should().Contain(statuses);
    }

    [Theory]
    [InlineData("/api/v1/me/profile", "get")]
    [InlineData("/api/v1/me/profile", "put")]
    [InlineData("/api/v1/me/sessions/revoke", "post")]
    [InlineData("/api/v1/me/deletion", "post")]
    public async Task OpenApiDocument_ShouldDescribeUnauthorizedAsProblem(string path, string method)
    {
        var client = factory.CreateClient();

        using var document = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));

        var unauthorized = document.RootElement
            .GetProperty("paths")
            .GetProperty(path)
            .GetProperty(method)
            .GetProperty("responses")
            .GetProperty("401");
        unauthorized.GetProperty("content").TryGetProperty("application/problem+json", out _).Should().BeTrue();
    }

    [Fact]
    public async Task OpenApiDocument_ShouldRequireBearerForRevokeAllSessions()
    {
        var client = factory.CreateClient();

        using var document = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));

        var operation = document.RootElement
            .GetProperty("paths")
            .GetProperty("/api/v1/me/sessions/revoke")
            .GetProperty("post");
        operation.GetProperty("operationId").GetString().Should().Be("RevokeAllSessions");
        operation.GetProperty("security").EnumerateArray()
            .Should().ContainSingle()
            .Which.TryGetProperty("BearerAuth", out _).Should().BeTrue();
    }

    [Fact]
    public async Task OpenApiDocument_ShouldRequireBearerForDeleteAccount()
    {
        var client = factory.CreateClient();

        using var document = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));

        var operation = document.RootElement
            .GetProperty("paths")
            .GetProperty("/api/v1/me/deletion")
            .GetProperty("post");
        operation.GetProperty("operationId").GetString().Should().Be("DeleteAccount");
        operation.GetProperty("security").EnumerateArray()
            .Should().ContainSingle()
            .Which.TryGetProperty("BearerAuth", out _).Should().BeTrue();
        operation.GetProperty("responses").EnumerateObject().Select(response => response.Name)
            .Should().Contain(["204", "400", "401", "403", "409", "429"]);
    }

    [Fact]
    public async Task OpenApiDocument_ShouldPublishTheErrorCodesOfTheService()
    {
        using var document = await GetErrorCodeDocumentAsync();

        ErrorCodeContract.ReadPublishedCodes(document, IdentityErrorCodes.Catalog)
            .Should().Equal(IdentityErrorCodes.Catalog.Codes);
    }

    [Fact]
    public async Task OpenApiDocument_ShouldDescribeEveryErrorWithTheProblemsOfTheService()
    {
        using var document = await GetErrorCodeDocumentAsync();

        ErrorCodeContract.FindErrorResponsesWithoutServiceProblem(document, IdentityErrorCodes.Catalog).Should().BeEmpty();
        var schemas = ErrorCodeContract.Schemas(document);
        schemas.TryGetProperty("ProblemDetails", out _).Should().BeFalse();
        schemas.TryGetProperty("HttpValidationProblemDetails", out _).Should().BeFalse();
    }

    [Theory]
    [InlineData("IdentityProblem")]
    [InlineData("IdentityValidationProblem")]
    [InlineData("IdentityFieldError")]
    public async Task OpenApiDocument_ShouldTypeTheCodeOfTheProblemsWithTheErrorCodes(string schemaName)
    {
        using var document = await GetErrorCodeDocumentAsync();

        ErrorCodeContract.Schemas(document).GetProperty(schemaName)
            .GetProperty("properties").GetProperty("code").GetProperty("$ref").GetString()
            .Should().Be("#/components/schemas/IdentityErrorCode");
    }

    [Fact]
    public async Task OpenApiDocument_ShouldDescribeTheOAuthErrorWithTheErrorCodes()
    {
        using var document = await GetErrorCodeDocumentAsync();

        var properties = ErrorCodeContract.Schemas(document).GetProperty("IdentityOAuthError").GetProperty("properties");
        properties.TryGetProperty("error", out _).Should().BeTrue();
        properties.TryGetProperty("error_description", out _).Should().BeTrue();
        properties.GetProperty("error_code").GetProperty("$ref").GetString()
            .Should().Be("#/components/schemas/IdentityErrorCode");
    }

    private async Task<JsonDocument> GetErrorCodeDocumentAsync() =>
        JsonDocument.Parse(await factory.CreateClient().GetStringAsync("/openapi/v1.json"));
}
