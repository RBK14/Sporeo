using System.Text.Json;
using FluentAssertions;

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

        var document = await client.GetStringAsync("/openapi/v1.json");

        document.Should().NotContain("connect/token");
    }
}
