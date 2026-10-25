using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Sporeo.Gateway.Tests.Infrastructure;

namespace Sporeo.Gateway.Tests.Routing;

public sealed class RoutingTests(GatewayApiFactory factory) : IClassFixture<GatewayApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    // An administrator passes every route policy, so the routing is tested apart from the authorization.
    private readonly HttpClient _adminClient = factory.CreateClient(factory.Tokens.Admin());

    [Theory]
    [InlineData("/.well-known/openid-configuration", GatewayApiFactory.IdentityApi)]
    [InlineData("/.well-known/jwks", GatewayApiFactory.IdentityApi)]
    [InlineData("/api/v1/auth/register", GatewayApiFactory.IdentityApi)]
    [InlineData("/api/v1/me/profile", GatewayApiFactory.IdentityApi)]
    [InlineData("/api/v1/me/sessions/revoke", GatewayApiFactory.IdentityApi)]
    [InlineData("/api/v1/locations/autocomplete", GatewayApiFactory.LocationApi)]
    [InlineData("/api/v1/sports", GatewayApiFactory.FixturesApi)]
    [InlineData("/api/v1/leagues", GatewayApiFactory.FixturesApi)]
    [InlineData("/api/v1/leagues/3fa85f64-5717-4562-b3fc-2c963f66afa6", GatewayApiFactory.FixturesApi)]
    [InlineData("/api/v1/fixtures/nearby", GatewayApiFactory.FixturesApi)]
    [InlineData("/api/v1/venues/3fa85f64-5717-4562-b3fc-2c963f66afa6", GatewayApiFactory.FixturesApi)]
    [InlineData("/api/v1/admin/dashboard", GatewayApiFactory.FixturesApi)]
    [InlineData("/api/v1/admin/seasons/3fa85f64-5717-4562-b3fc-2c963f66afa6/set-current", GatewayApiFactory.FixturesApi)]
    public async Task Request_ShouldReachTheServiceOfItsPrefixWithThePathUnchanged(string path, string service)
    {
        var echo = await _adminClient.GetFromJsonAsync<EchoResponse>($"{path}?query=kraków&page=2");

        echo!.Service.Should().Be(service);
        echo.Method.Should().Be("GET");
        echo.Path.Should().Be(path);
        echo.Query.Should().Be("?query=krak%C3%B3w&page=2");
    }

    [Fact]
    public async Task TokenRequest_ShouldReachIdentityWithTheFormBodyAndAuthorizationUnchanged()
    {
        const string form = "grant_type=password&username=admin%40sporeo.local&password=Admin123&client_id=sporeo-web";
        using var request = new HttpRequestMessage(HttpMethod.Post, "/connect/token")
        {
            Content = new StringContent(form, MediaTypeHeaderValue.Parse("application/x-www-form-urlencoded"))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "access-token");

        using var response = await _client.SendAsync(request);

        var echo = await response.Content.ReadFromJsonAsync<EchoResponse>();
        echo!.Service.Should().Be(GatewayApiFactory.IdentityApi);
        echo.Method.Should().Be("POST");
        echo.Path.Should().Be("/connect/token");
        echo.Body.Should().Be(form);
        echo.Headers["Authorization"].Should().Be("Bearer access-token");
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/api/v1/unknown")]
    [InlineData("/api/v1/sportsx")]
    [InlineData("/api/v2/sports")]
    [InlineData("/api/v1")]
    [InlineData("/connections")]
    [InlineData("/openapi/v1.json")]
    [InlineData("/scalar/v1")]
    public async Task UnknownPath_ShouldReturnNotFoundFromTheGatewayWithoutReachingAnyService(string path)
    {
        using var response = await _client.GetAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem!.Status.Should().Be(StatusCodes.Status404NotFound);
        factory.ReceivedRequests.Should().NotContain(request => request.Path == path);
    }

    [Fact]
    public async Task EmptyErrorResponseOfAService_ShouldPassThroughWithoutProblemDetails()
    {
        // The gateway accepts the token, but the service refuses it on its own, like a token of a revoked session.
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/me/sessions/revoke");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", factory.Tokens.User());
        request.Headers.Add(EchoBackend.RespondHeader, EchoBackend.EmptyUnauthorized);

        using var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType.Should().BeNull();
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task OAuthErrorOfTheTokenEndpoint_ShouldPassThroughUnchanged()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/connect/token")
        {
            Content = new FormUrlEncodedContent([new("grant_type", "password")])
        };
        request.Headers.Add(EchoBackend.RespondHeader, EchoBackend.OAuthError);

        using var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.ToString().Should().Be("application/json; charset=UTF-8");
        (await response.Content.ReadAsStringAsync()).Should().Be(EchoBackend.OAuthErrorBody);
    }
}
