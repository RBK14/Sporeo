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
using Sporeo.Identity.Core.EmailConfirmation.Emails;
using Sporeo.Identity.Core.Passwords.Emails;
using Sporeo.Identity.Infrastructure.Accounts;

namespace Sporeo.Identity.Api.Tests.Endpoints;

[Collection(IdentityPostgresCollection.Name)]
public sealed class EmailConfirmationTests(IdentityTokenApiFactory factory)
{
    private const string ConfirmEmailPath = "/api/v1/auth/confirm-email";
    private const string ResendConfirmationPath = "/api/v1/auth/resend-confirmation";

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Registration_ThenTheLinkFromTheEmail_ShouldConfirmTheAddress()
    {
        var email = $"user-{Guid.NewGuid():N}@sporeo.local";
        using var registration = await _client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterUserRequest(email, IdentityTokenApiFactory.UserPassword, "Player"));
        var userId = (await registration.Content.ReadFromJsonAsync<RegisteredUserResponse>())!.UserId;

        // The bus is stopped in tests, so the consumer of the registration event is run by hand.
        await factory.SendEmailConfirmationAsync(userId);
        var (linkUserId, token) = factory.Emails.ReadLink(userId, EmailConfirmationEmail.Kind);

        using var response = await ConfirmEmailAsync(linkUserId, token);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await IsEmailConfirmedAsync(userId)).Should().BeTrue();
        factory.Emails.SentTo(userId).Single().TextBody
            .Should().StartWith("Confirm your e-mail address")
            .And.Contain($"{IdentityTokenApiFactory.FrontendBaseUrl}confirm-email?userId={userId:D}&token=");
    }

    [Fact]
    public async Task ConfirmEmail_WithTheSameLinkTwice_ShouldSucceedBothTimes()
    {
        var (userId, email) = await factory.CreateUnconfirmedUserAsync();
        var token = await RequestLinkAsync(userId, email);
        (await ConfirmEmailAsync(userId, token)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var again = await ConfirmEmailAsync(userId, token);

        again.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task ConfirmEmail_WithTokenOfAnotherAccount_ShouldReturnInvalidConfirmationToken()
    {
        var (userId, email) = await factory.CreateUnconfirmedUserAsync();
        var (otherId, _) = await factory.CreateUnconfirmedUserAsync();
        var token = await RequestLinkAsync(userId, email);

        using var response = await ConfirmEmailAsync(otherId, token);

        await ShouldBeInvalidConfirmationTokenAsync(response);
        (await IsEmailConfirmedAsync(otherId)).Should().BeFalse();
    }

    [Fact]
    public async Task ConfirmEmail_WithAPasswordResetLink_ShouldReturnInvalidConfirmationToken()
    {
        var (userId, email) = await factory.CreateUnconfirmedUserAsync();
        (await _client.PostAsJsonAsync("/api/v1/auth/forgot-password", new ForgotPasswordRequest(email)))
            .StatusCode.Should().Be(HttpStatusCode.Accepted);
        var resetToken = factory.Emails.ReadLink(userId, PasswordResetEmail.Kind).Token;

        using var response = await ConfirmEmailAsync(userId, resetToken);

        await ShouldBeInvalidConfirmationTokenAsync(response);
        (await IsEmailConfirmedAsync(userId)).Should().BeFalse();
    }

    [Fact]
    public async Task ConfirmEmail_AfterAPasswordResetChangedTheSecurityStamp_ShouldReturnInvalidConfirmationToken()
    {
        var (userId, email) = await factory.CreateUnconfirmedUserAsync();
        var token = await RequestLinkAsync(userId, email);
        (await _client.PostAsJsonAsync("/api/v1/auth/forgot-password", new ForgotPasswordRequest(email)))
            .StatusCode.Should().Be(HttpStatusCode.Accepted);
        var resetToken = factory.Emails.ReadLink(userId, PasswordResetEmail.Kind).Token;
        (await _client.PostAsJsonAsync(
                "/api/v1/auth/reset-password",
                new ResetPasswordRequest(userId, resetToken, "NewPlayer123")))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var response = await ConfirmEmailAsync(userId, token);

        await ShouldBeInvalidConfirmationTokenAsync(response);
        (await IsEmailConfirmedAsync(userId)).Should().BeFalse();
    }

    [Theory]
    [InlineData("not-a-token")]
    [InlineData("YWJj")]
    public async Task ConfirmEmail_WithBadToken_ShouldReturnInvalidConfirmationToken(string token)
    {
        var (userId, _) = await factory.CreateUnconfirmedUserAsync();

        await ShouldBeInvalidConfirmationTokenAsync(await ConfirmEmailAsync(userId, token));
    }

    [Fact]
    public async Task ConfirmEmail_WithMissingValues_ShouldReturnValidationProblem()
    {
        using var response = await ConfirmEmailAsync(Guid.Empty, "");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await ShouldReportFieldAsync(response, "UserId");
        await ShouldReportFieldAsync(response, "Token");
    }

    [Fact]
    public async Task ResendConfirmation_ForUnconfirmedAccount_ShouldAcceptAndSendTheLink()
    {
        var (userId, email) = await factory.CreateUnconfirmedUserAsync();

        using var response = await ResendConfirmationAsync($"  {email} ");

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        factory.Emails.ReadLink(userId, EmailConfirmationEmail.Kind).UserId.Should().Be(userId);
    }

    [Fact]
    public async Task ResendConfirmation_ForConfirmedAccount_ShouldAnswerTheSameWithoutSending()
    {
        var (userId, email) = await factory.CreateUserAsync();

        using var response = await ResendConfirmationAsync(email);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        factory.Emails.SentTo(userId).Should().BeEmpty();
    }

    [Fact]
    public async Task ResendConfirmation_ForUnknownAddress_ShouldAnswerTheSameWithoutSending()
    {
        var sentBefore = factory.Emails.Sent.Count;

        using var response = await ResendConfirmationAsync($"nobody-{Guid.NewGuid():N}@sporeo.local");

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
        factory.Emails.Sent.Count.Should().Be(sentBefore);
    }

    [Fact]
    public async Task ResendConfirmation_WithMalformedAddress_ShouldReturnValidationProblem()
    {
        using var response = await ResendConfirmationAsync("not-an-address");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await ShouldReportFieldAsync(response, "Email");
    }

    private async Task<string> RequestLinkAsync(Guid userId, string email)
    {
        using var response = await ResendConfirmationAsync(email);
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);

        return factory.Emails.ReadLink(userId, EmailConfirmationEmail.Kind).Token;
    }

    private async Task<bool> IsEmailConfirmedAsync(Guid userId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();

        return await userManager.IsEmailConfirmedAsync((await userManager.FindByIdAsync(userId.ToString()))!);
    }

    private Task<HttpResponseMessage> ConfirmEmailAsync(Guid userId, string token) =>
        _client.PostAsJsonAsync(ConfirmEmailPath, new ConfirmEmailRequest(userId, token));

    private Task<HttpResponseMessage> ResendConfirmationAsync(string email) =>
        _client.PostAsJsonAsync(ResendConfirmationPath, new ResendEmailConfirmationRequest(email));

    private static async Task ShouldBeInvalidConfirmationTokenAsync(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("Account.InvalidConfirmationToken");
    }

    private static async Task ShouldReportFieldAsync(HttpResponseMessage response, string field)
    {
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        problem.RootElement.GetProperty("errors").EnumerateObject().Select(property => property.Name)
            .Should().Contain(name => string.Equals(name, field, StringComparison.OrdinalIgnoreCase));
    }
}
