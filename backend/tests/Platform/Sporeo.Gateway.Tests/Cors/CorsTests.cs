using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Sporeo.Gateway.Cors;
using Sporeo.Gateway.Tests.Infrastructure;

namespace Sporeo.Gateway.Tests.Cors;

public sealed class CorsTests(CorsTests.WebAppGatewayFactory factory) : IClassFixture<CorsTests.WebAppGatewayFactory>
{
    private const string WebApp = "http://localhost:5173";
    private const string OtherSite = "https://evil.example";

    private readonly HttpClient _client = factory.CreateClient();

    [Theory]
    [InlineData("/api/v1/admin/sports", "POST")]
    [InlineData("/api/v1/me/profile", "PUT")]
    [InlineData("/connect/token", "POST")]
    public async Task PreflightFromTheWebApp_ShouldBeAllowedByTheGatewayWithoutReachingAnyService(
        string path,
        string method)
    {
        // A preflight carries no token, so on a protected route it must be answered before the authorization.
        using var response = await _client.SendAsync(Preflight(path, method, WebApp));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        response.Headers.GetValues("Access-Control-Allow-Origin").Should().Equal(WebApp);
        response.Headers.GetValues("Access-Control-Allow-Methods").Should().Equal(method);
        response.Headers.GetValues("Access-Control-Allow-Headers").Should().Equal("authorization,content-type");
        response.Headers.Contains("Access-Control-Allow-Credentials").Should().BeFalse();
        factory.ReceivedRequests.Should().NotContain(request => request.Path == path);
    }

    [Fact]
    public async Task PreflightFromAnotherOrigin_ShouldGetNoCorsHeadersAndReachNoService()
    {
        using var response = await _client.SendAsync(Preflight("/api/v1/leagues", "GET", OtherSite));

        response.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
        response.Headers.Contains("Access-Control-Allow-Methods").Should().BeFalse();
        factory.ReceivedRequests.Should().NotContain(request => request.Path == "/api/v1/leagues");
    }

    [Fact]
    public async Task RequestFromTheWebApp_ShouldGetTheResponseOfTheServiceWithTheCorsHeaders()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/sports");
        request.Headers.Add("Origin", WebApp);

        using var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.GetValues("Access-Control-Allow-Origin").Should().Equal(WebApp);
        response.Headers.GetValues("Access-Control-Expose-Headers").Should().Equal("Retry-After,Location");
        response.Headers.Contains("Access-Control-Allow-Credentials").Should().BeFalse();
        var echo = await response.Content.ReadFromJsonAsync<EchoResponse>();
        echo!.Service.Should().Be(GatewayApiFactory.FixturesApi);
    }

    [Fact]
    public async Task RequestFromAnotherOrigin_ShouldGetNoCorsHeaders()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/sports");
        request.Headers.Add("Origin", OtherSite);

        using var response = await _client.SendAsync(request);

        response.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }

    [Fact]
    public async Task ErrorOfTheGateway_ShouldCarryTheCorsHeaders_SoTheWebAppCanReadIt()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me/profile");
        request.Headers.Add("Origin", WebApp);

        using var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Headers.GetValues("Access-Control-Allow-Origin").Should().Equal(WebApp);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem!.Status.Should().Be(StatusCodes.Status401Unauthorized);
    }

    [Theory]
    [InlineData("http://localhost:5173/")]
    [InlineData("http://localhost:5173/admin")]
    [InlineData("http://localhost:5173?page=1")]
    [InlineData("localhost:5173")]
    [InlineData("ftp://localhost:5173")]
    [InlineData("*")]
    public void InvalidOrigin_ShouldStopTheGateway(string origin)
    {
        using var invalid = new GatewayApiFactoryWith(new Dictionary<string, string>
        {
            ["Cors:AllowedOrigins:0"] = origin
        });

        var start = () => invalid.Services;

        start.Should().Throw<OptionsValidationException>()
            .Which.OptionsType.Should().Be<GatewayCorsOptions>();
    }

    private static HttpRequestMessage Preflight(string path, string method, string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, path);
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", method);
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");

        return request;
    }

    public sealed class WebAppGatewayFactory : GatewayApiFactory
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["Cors:AllowedOrigins:0"] = WebApp
        };
    }

    // Validation runs before the gateway forwards anything, so this factory needs no running backends.
    private sealed class GatewayApiFactoryWith(IReadOnlyDictionary<string, string> settings) : GatewayApiFactory
    {
        protected override IReadOnlyDictionary<string, string> Settings => settings;
    }
}
