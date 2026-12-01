// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Sporeo.Identity.Api.Tests.Infrastructure;
using Sporeo.Identity.Contracts.Accounts;
using Sporeo.Identity.Core.Passwords.Emails;
using Sporeo.Identity.Core.Sessions;

namespace Sporeo.Identity.Api.Tests.Endpoints;

[Collection(IdentityPostgresCollection.Name)]
public sealed class PasswordResetTests(IdentityTokenApiFactory factory)
{
    private const string ForgotPasswordPath = "/api/v1/auth/forgot-password";
    private const string ResetPasswordPath = "/api/v1/auth/reset-password";
    private const string UserPassword = IdentityTokenApiFactory.UserPassword;
    private const string NewPassword = "NewPlayer123";

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task ForgotPassword_ForExistingAccount_ShouldAcceptAndSendTheLink()
    {
        var (userId, email) = await factory.CreateUserAsync();

        using var response = await ForgotPasswordAsync(email);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var (linkUserId, token) = factory.Emails.ReadLink(userId, PasswordResetEmail.Kind);
        linkUserId.Should().Be(userId);
        token.Should().NotBeNullOrWhiteSpace();
        factory.Emails.SentTo(userId).Single().TextBody
            .Should().StartWith("Reset your password")
            .And.Contain($"{IdentityTokenApiFactory.FrontendBaseUrl}reset-password?userId={userId:D}&token=");
    }

    [Fact]
    public async Task ForgotPassword_ForUnknownAddress_ShouldAnswerTheSameWithoutSending()
    {
        var sentBefore = factory.Emails.Sent.Count;

        using var response = await ForgotPasswordAsync($"nobody-{Guid.NewGuid():N}@sporeo.local");

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
        factory.Emails.Sent.Count.Should().Be(sentBefore);
    }

    [Fact]
    public async Task ForgotPassword_WithMalformedAddress_ShouldReturnValidationProblem()
    {
        using var response = await ForgotPasswordAsync("not-an-address");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await ShouldReportFieldAsync(response, "Email");
    }

    [Fact]
    public async Task ResetPassword_WithTheLink_ShouldSetTheNewPasswordAndEndEverySession()
    {
        var (userId, email) = await factory.CreateUserAsync();
        var web = await TokenRequests.PasswordAsync(_client, email, UserPassword, SignInClients.Web);
        var mobile = await TokenRequests.PasswordAsync(_client, email, UserPassword, SignInClients.Mobile);
        var token = await RequestLinkAsync(userId, email);

        using var response = await ResetPasswordAsync(userId, token, NewPassword);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await TokenRequests.PasswordAsync(_client, email, NewPassword)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await TokenRequests.PasswordAsync(_client, email, UserPassword)).Error.Should().Be("invalid_grant");
        (await TokenRequests.RefreshAsync(_client, web.RefreshToken!, SignInClients.Web)).Error.Should().Be("invalid_grant");
        (await TokenRequests.RefreshAsync(_client, mobile.RefreshToken!, SignInClients.Mobile)).Error.Should().Be("invalid_grant");
        factory.Emails.SentTo(userId).Should().Contain(message => message.Kind == PasswordChangedEmail.Kind);
    }

    [Fact]
    public async Task ResetPassword_WithTheSameLinkTwice_ShouldRejectTheSecondUse()
    {
        var (userId, email) = await factory.CreateUserAsync();
        var token = await RequestLinkAsync(userId, email);
        (await ResetPasswordAsync(userId, token, NewPassword)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var again = await ResetPasswordAsync(userId, token, "Another123");

        again.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await again.Content.ReadAsStringAsync()).Should().Contain("Account.InvalidResetToken");
        (await TokenRequests.PasswordAsync(_client, email, NewPassword)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ResetPassword_WithTokenOfAnotherAccount_ShouldReturnInvalidResetToken()
    {
        var (userId, email) = await factory.CreateUserAsync();
        var (otherId, _) = await factory.CreateUserAsync();
        var token = await RequestLinkAsync(userId, email);

        using var response = await ResetPasswordAsync(otherId, token, NewPassword);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("Account.InvalidResetToken");
    }

    [Theory]
    [InlineData("not-a-token")]
    [InlineData("YWJj")]
    public async Task ResetPassword_WithBadToken_ShouldReturnInvalidResetToken(string token)
    {
        var (userId, email) = await factory.CreateUserAsync();

        using var response = await ResetPasswordAsync(userId, token, NewPassword);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("Account.InvalidResetToken");
        (await TokenRequests.PasswordAsync(_client, email, UserPassword)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ResetPassword_ForUnknownAccount_ShouldAnswerLikeABadToken()
    {
        // The answer must not tell whether an account has the id.
        var (userId, email) = await factory.CreateUserAsync();
        var token = await RequestLinkAsync(userId, email);

        using var response = await ResetPasswordAsync(Guid.NewGuid(), token, NewPassword);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("Account.InvalidResetToken");
    }

    [Fact]
    public async Task ResetPassword_WithWeakPassword_ShouldReportTheNewPasswordFieldAndKeepTheLinkValid()
    {
        var (userId, email) = await factory.CreateUserAsync();
        var token = await RequestLinkAsync(userId, email);

        using var weak = await ResetPasswordAsync(userId, token, "weak");

        weak.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await ShouldReportFieldAsync(weak, "NewPassword");
        (await ResetPasswordAsync(userId, token, NewPassword)).StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task ResetPassword_ForLockedOutAccount_ShouldLetItSignInAtOnce()
    {
        var (userId, email) = await factory.CreateUserAsync();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await TokenRequests.PasswordAsync(_client, email, "Wrong1234");
        }

        (await TokenRequests.PasswordAsync(_client, email, UserPassword)).ErrorDescription.Should().Contain("locked");

        var token = await RequestLinkAsync(userId, email);
        (await ResetPasswordAsync(userId, token, NewPassword)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await TokenRequests.PasswordAsync(_client, email, NewPassword)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task<string> RequestLinkAsync(Guid userId, string email)
    {
        using var response = await ForgotPasswordAsync(email);
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);

        return factory.Emails.ReadLink(userId, PasswordResetEmail.Kind).Token;
    }

    private Task<HttpResponseMessage> ForgotPasswordAsync(string email) =>
        _client.PostAsJsonAsync(ForgotPasswordPath, new ForgotPasswordRequest(email));

    private Task<HttpResponseMessage> ResetPasswordAsync(Guid userId, string token, string newPassword) =>
        _client.PostAsJsonAsync(ResetPasswordPath, new ResetPasswordRequest(userId, token, newPassword));

    private static async Task ShouldReportFieldAsync(HttpResponseMessage response, string field)
    {
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        problem.RootElement.GetProperty("errors").EnumerateObject().Select(property => property.Name)
            .Should().Contain(name => string.Equals(name, field, StringComparison.OrdinalIgnoreCase));
    }
}
