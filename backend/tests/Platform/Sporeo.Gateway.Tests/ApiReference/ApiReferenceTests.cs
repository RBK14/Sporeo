using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Sporeo.Gateway.Tests.Infrastructure;

namespace Sporeo.Gateway.Tests.ApiReference;

// The factory runs in Development, where the reference is exposed by default.
public sealed class ApiReferenceTests(GatewayApiFactory factory) : IClassFixture<GatewayApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Theory]
    [InlineData("/openapi/identity.json", GatewayApiFactory.IdentityApi)]
    [InlineData("/openapi/fixtures.json", GatewayApiFactory.FixturesApi)]
    [InlineData("/openapi/location.json", GatewayApiFactory.LocationApi)]
    public async Task DocumentOfAService_ShouldBeReadFromTheDocumentOfThatService(string path, string service)
    {
        var echo = await _client.GetFromJsonAsync<EchoResponse>(path);

        echo!.Service.Should().Be(service);
        echo.Path.Should().Be("/openapi/v1.json");
    }

    [Fact]
    public async Task Reference_ShouldListTheDocumentOfEveryService()
    {
        using var response = await _client.GetAsync("/scalar");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("text/html");
        var html = await response.Content.ReadAsStringAsync();
        // Scalar resolves the document addresses against its own path, /scalar/, so they lead to /openapi/*.json.
        html.Should().Contain("""{"title":"Identity","url":"openapi/identity.json"}""")
            .And.Contain("""{"title":"Fixtures","url":"openapi/fixtures.json"}""")
            .And.Contain("""{"title":"Location","url":"openapi/location.json"}""")
            .And.Contain("""{"title":"Gateway","url":"openapi/gateway.json"}""");
    }

    [Fact]
    public async Task UnknownDocument_ShouldReturnNotFoundFromTheGatewayWithoutReachingAnyService()
    {
        const string path = "/openapi/unknown.json";

        using var response = await _client.GetAsync(path);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "Gateway.RouteNotFound");
        factory.ReceivedRequests.Should().NotContain(request => request.Path == path);
    }
}
