// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.Identity.Api.Tests.Infrastructure;
using Sporeo.Identity.Contracts.Accounts;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Sessions;
using Sporeo.Identity.Infrastructure.Accounts;

namespace Sporeo.Identity.Api.Tests.Endpoints;

[Collection(IdentityPostgresCollection.Name)]
public sealed class RegistrationTests(IdentityTokenApiFactory factory) : IClassFixture<IdentityTokenApiFactory>
{
    private const string RegisterPath = "/api/v1/auth/register";
    private const string Password = "Player123";

    [Fact]
    public async Task Register_ShouldCreateAccountThatCanSignIn()
    {
        var client = factory.CreateClient();
        var email = NewEmail();

        using var response = await client.PostAsJsonAsync(RegisterPath, new RegisterUserRequest(email, Password, "Player"));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var registered = await response.Content.ReadFromJsonAsync<RegisteredUserResponse>();
        registered!.UserId.Should().NotBeEmpty();

        var signIn = await TokenRequests.PasswordAsync(client, email, Password, SignInClients.Mobile);
        signIn.StatusCode.Should().Be(HttpStatusCode.OK);
        signIn.ReadAccessToken().Subject.Should().Be(registered.UserId.ToString());
    }

    [Fact]
    public async Task Register_ShouldRecordTheRegistrationEventInTheOutbox()
    {
        var client = factory.CreateClient();
        var email = NewEmail();

        using var response = await client.PostAsJsonAsync(
            RegisterPath,
            new RegisterUserRequest(email, Password, "  Player One  "));
        var registered = await response.Content.ReadFromJsonAsync<RegisteredUserResponse>();

        var events = await factory.GetOutboxRegistrationsAsync(registered!.UserId);

        var registration = events.Should().ContainSingle().Subject;
        registration.UserId.Should().Be(registered.UserId);
        registration.Email.Should().Be(email);
        registration.DisplayName.Should().Be("Player One");
    }

    [Fact]
    public async Task Register_WithRoleInBody_ShouldGrantUserRoleOnly()
    {
        var client = factory.CreateClient();
        var email = NewEmail();

        // An over-posted role must be ignored: the request model has no role and sign-up never grants more.
        using var response = await client.PostAsJsonAsync(RegisterPath, new
        {
            email,
            password = Password,
            displayName = "Mallory",
            role = Roles.Admin,
            roles = new[] { Roles.Admin }
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var registered = await response.Content.ReadFromJsonAsync<RegisteredUserResponse>();

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            var user = await userManager.FindByIdAsync(registered!.UserId.ToString());
            (await userManager.GetRolesAsync(user!)).Should().Equal(Roles.User);
        }

        // The web client is the one that would carry the Admin role, so it must not show up there either.
        var signIn = await TokenRequests.PasswordAsync(client, email, Password, SignInClients.Web);
        signIn.Roles().Should().Equal(Roles.User);
    }

    [Fact]
    public async Task Register_WhenEmailIsTaken_ShouldReturnConflict()
    {
        var client = factory.CreateClient();
        var email = NewEmail();
        (await client.PostAsJsonAsync(RegisterPath, new RegisterUserRequest(email, Password, "Player")))
            .StatusCode.Should().Be(HttpStatusCode.Created);

        using var response = await client.PostAsJsonAsync(
            RegisterPath,
            new RegisterUserRequest(email.ToUpperInvariant(), Password, "Player"));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        problem.RootElement.GetProperty("code").GetString().Should().Be("Account.EmailTaken");
    }

    [Fact]
    public async Task Register_WithWeakPassword_ShouldReturnPasswordErrors()
    {
        var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(RegisterPath, new RegisterUserRequest(NewEmail(), "weak", "Player"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var errors = await ReadErrorFieldsAsync(response);
        errors.Should().Equal("password");
    }

    [Theory]
    [InlineData("not-an-email", "Player", "email")]
    [InlineData("valid@sporeo.local", " a ", "displayName")]
    public async Task Register_WithInvalidField_ShouldReturnValidationProblem(string email, string displayName, string field)
    {
        var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(RegisterPath, new RegisterUserRequest(email, Password, displayName));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ReadErrorFieldsAsync(response)).Should().Equal(field);
    }

    private static string NewEmail() => $"player-{Guid.NewGuid():N}@sporeo.local";

    private static async Task<IReadOnlyList<string>> ReadErrorFieldsAsync(HttpResponseMessage response)
    {
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        return problem.RootElement.GetProperty("errors").EnumerateObject().Select(field => field.Name).ToArray();
    }
}
