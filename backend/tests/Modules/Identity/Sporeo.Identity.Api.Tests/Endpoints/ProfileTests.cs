// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Sporeo.Identity.Api.Tests.Infrastructure;
using Sporeo.Identity.Contracts.Profiles;
using Sporeo.Identity.Core.Sessions;

namespace Sporeo.Identity.Api.Tests.Endpoints;

[Collection(IdentityPostgresCollection.Name)]
public sealed class ProfileTests(IdentityTokenApiFactory factory)
{
    private const string ProfilePath = "/api/v1/me/profile";

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Get_WithoutToken_ShouldReturnUnauthorizedProblem()
    {
        using var response = await _client.GetAsync(ProfilePath);

        await AssertUnauthorizedProblemAsync(response);
    }

    [Fact]
    public async Task Put_WithoutToken_ShouldReturnUnauthorizedProblem()
    {
        using var response = await _client.PutAsJsonAsync(ProfilePath, new UpdateUserProfileRequest("Player"));

        await AssertUnauthorizedProblemAsync(response);
    }

    [Fact]
    public async Task Get_BeforeTheProfileIsCreated_ShouldReturnNotFound()
    {
        var (_, accessToken) = await SignInNewUserAsync();

        using var response = await SendAsync(HttpMethod.Get, accessToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ReadCodeAsync(response)).Should().Be("Profile.NotFound");
    }

    [Fact]
    public async Task Get_ShouldReturnTheProfileOfTheSignedInUserOnly()
    {
        var (userId, accessToken) = await SignInNewUserAsync();
        var (otherUserId, _) = await factory.CreateUserAsync();
        await factory.CreateProfileAsync(userId, "Player One");
        await factory.CreateProfileAsync(otherUserId, "Someone Else");

        using var response = await SendAsync(HttpMethod.Get, accessToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var profile = await response.Content.ReadFromJsonAsync<UserProfileResponse>();
        profile!.UserId.Should().Be(userId);
        profile.DisplayName.Should().Be("Player One");
        profile.UpdatedAt.Should().Be(profile.CreatedAt);
    }

    [Fact]
    public async Task Put_ShouldStoreTheTrimmedName()
    {
        var (userId, accessToken) = await SignInNewUserAsync();
        await factory.CreateProfileAsync(userId);

        using var response = await SendAsync(HttpMethod.Put, accessToken, new UpdateUserProfileRequest("  New Name  "));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await response.Content.ReadFromJsonAsync<UserProfileResponse>();
        updated!.DisplayName.Should().Be("New Name");
        updated.UpdatedAt.Should().BeOnOrAfter(updated.CreatedAt);

        using var read = await SendAsync(HttpMethod.Get, accessToken);
        (await read.Content.ReadFromJsonAsync<UserProfileResponse>())!.DisplayName.Should().Be("New Name");
    }

    [Fact]
    public async Task Put_WithInvalidName_ShouldReturnValidationProblem()
    {
        var (userId, accessToken) = await SignInNewUserAsync();
        await factory.CreateProfileAsync(userId);

        using var response = await SendAsync(HttpMethod.Put, accessToken, new UpdateUserProfileRequest(" a "));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        problem.RootElement.GetProperty("errors").EnumerateObject().Select(field => field.Name)
            .Should().Equal("displayName");
    }

    [Fact]
    public async Task Put_BeforeTheProfileIsCreated_ShouldReturnNotFound()
    {
        var (_, accessToken) = await SignInNewUserAsync();

        using var response = await SendAsync(HttpMethod.Put, accessToken, new UpdateUserProfileRequest("Player"));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ReadCodeAsync(response)).Should().Be("Profile.NotFound");
    }

    private async Task<(Guid UserId, string AccessToken)> SignInNewUserAsync()
    {
        var (userId, email) = await factory.CreateUserAsync();
        var signIn = await TokenRequests.PasswordAsync(_client, email, IdentityTokenApiFactory.UserPassword, SignInClients.Mobile);

        return (userId, signIn.AccessToken!);
    }

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string accessToken, object? body = null)
    {
        var request = new HttpRequestMessage(method, ProfilePath);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return _client.SendAsync(request);
    }

    private static async Task<string?> ReadCodeAsync(HttpResponseMessage response)
    {
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        return problem.RootElement.GetProperty("code").GetString();
    }

    // The validation of OpenIddict challenges without a body; the status code pages write the ProblemDetails
    // that the OpenAPI document promises.
    private static async Task AssertUnauthorizedProblemAsync(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (response.Content.Headers.ContentType?.MediaType).Should().Be("application/problem+json");

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        body.RootElement.GetProperty("status").GetInt32().Should().Be((int)HttpStatusCode.Unauthorized);
        body.RootElement.GetProperty("code").GetString().Should().Be("Auth.Unauthorized");
    }
}
