// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Api.Authentication;

namespace Sporeo.Fixtures.Api.Tests.Endpoints;

/// <summary>
/// Every administration endpoint requires the Admin policy, and the public endpoints stay public. The routes are read
/// from the running API, so an endpoint added later without the policy fails here.
/// </summary>
public sealed partial class AdminAuthorizationTests : IClassFixture<FixturesApiFactory>
{
    private const string AdminPrefix = "api/v1/admin";

    private readonly FixturesApiFactory _factory;

    public AdminAuthorizationTests(FixturesApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public void AdminEndpoints_ShouldRequireTheAdminPolicy()
    {
        var adminEndpoints = ApiEndpoints().Where(IsAdmin).ToList();

        adminEndpoints.Should().NotBeEmpty();
        adminEndpoints.Should().AllSatisfy(endpoint => endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>()
            .Should().Contain(data => data.Policy == AuthorizationPolicies.Admin, endpoint.RoutePattern.RawText));
    }

    [Fact]
    public void PublicEndpoints_ShouldNotRequireAuthorization()
    {
        var publicEndpoints = ApiEndpoints().Where(endpoint => !IsAdmin(endpoint)).ToList();

        publicEndpoints.Should().NotBeEmpty();
        publicEndpoints.Should().AllSatisfy(endpoint => endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>()
            .Should().BeEmpty(endpoint.RoutePattern.RawText));
    }

    [Fact]
    public async Task AdminEndpoints_WithoutToken_ShouldReturnUnauthorizedProblem()
    {
        using var client = _factory.CreateClient();

        await AssertEveryAdminEndpointAnswersAsync(client, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AdminEndpoints_WithUserToken_ShouldReturnForbiddenProblem()
    {
        using var client = _factory.CreateClientWithRoles("User");

        await AssertEveryAdminEndpointAnswersAsync(client, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AdminEndpoint_WithAdminToken_ShouldSucceed()
    {
        using var client = _factory.CreateAdminClient();

        using var response = await client.GetAsync("/api/v1/admin/providers");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task PublicEndpoint_WithoutToken_ShouldReachTheEndpoint()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync($"/api/v1/leagues?sportId={Guid.Empty}");

        // The validation of the endpoint answers, not the authorization.
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private async Task AssertEveryAdminEndpointAnswersAsync(HttpClient client, HttpStatusCode expected)
    {
        var requests = ApiEndpoints().Where(IsAdmin)
            .SelectMany(endpoint => endpoint.Metadata.GetRequiredMetadata<HttpMethodMetadata>().HttpMethods
                .Select(method => (Method: method, Path: "/" + RouteParameter().Replace(endpoint.RoutePattern.RawText!, Guid.NewGuid().ToString()))))
            .ToList();

        requests.Should().NotBeEmpty();

        foreach (var (method, path) in requests)
        {
            // The authorization middleware answers before the endpoint, so no request reaches the database.
            using var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path));

            response.StatusCode.Should().Be(expected, $"{method} {path}");
            (response.Content.Headers.ContentType?.MediaType).Should().Be("application/problem+json", $"{method} {path}");

            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            body.RootElement.GetProperty("status").GetInt32().Should().Be((int)expected, $"{method} {path}");
        }
    }

    private IEnumerable<RouteEndpoint> ApiEndpoints() =>
        _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText?.StartsWith("api/", StringComparison.Ordinal) == true);

    private static bool IsAdmin(RouteEndpoint endpoint) =>
        endpoint.RoutePattern.RawText!.StartsWith(AdminPrefix, StringComparison.Ordinal);

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex RouteParameter();
}
