using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Sporeo.Identity.Api.Tests.Infrastructure;
using Sporeo.Identity.Contracts.Accounts;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Core.EmailConfirmation.Emails;
using Sporeo.Identity.Core.Passwords.Emails;

namespace Sporeo.Identity.Api.Tests.Endpoints;

/// <summary>
/// The flows while confirmed addresses are required (<c>Identity:Accounts:EmailConfirmation:Required</c>).
/// </summary>
[Collection(IdentitySqlServerCollection.Name)]
public sealed class EmailConfirmationRequiredTests(EmailConfirmationRequiredTests.EmailConfirmationRequiredApiFactory factory)
    : IClassFixture<EmailConfirmationRequiredTests.EmailConfirmationRequiredApiFactory>
{
    private const string UserPassword = IdentityTokenApiFactory.UserPassword;

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task SignIn_BeforeConfirmation_ShouldReturnInvalidGrantThatAsksForTheConfirmation()
    {
        var (_, email) = await factory.CreateUnconfirmedUserAsync();

        var response = await TokenRequests.PasswordAsync(_client, email, UserPassword);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Error.Should().Be("invalid_grant");
        response.ErrorDescription.Should().Be(Errors.SignIn.EmailNotConfirmed.Message);
    }

    [Fact]
        response.ErrorCode.Should().Be(Errors.SignIn.EmailNotConfirmed.Code);
    public async Task SignIn_BeforeConfirmationWithWrongPassword_ShouldNotTellTheAccountIsUnconfirmed()
    {
        var (_, email) = await factory.CreateUnconfirmedUserAsync();

        var response = await TokenRequests.PasswordAsync(_client, email, "Wrong1234");

        response.Error.Should().Be("invalid_grant");
        response.ErrorDescription.Should().Be(Errors.SignIn.InvalidCredentials.Message);
    }

    [Fact]
    public async Task SignIn_AfterConfirmation_ShouldIssueTokens()
    {
        var (userId, email) = await factory.CreateUnconfirmedUserAsync();
        await factory.SendEmailConfirmationAsync(userId);
        var token = factory.Emails.ReadLink(userId, EmailConfirmationEmail.Kind).Token;

        (await _client.PostAsJsonAsync("/api/v1/auth/confirm-email", new ConfirmEmailRequest(userId, token)))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);

        var response = await TokenRequests.PasswordAsync(_client, email, UserPassword);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.AccessToken.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task SignIn_AsTheSeededAdministrator_ShouldNeedNoConfirmation()
    {
        var response = await TokenRequests.PasswordAsync(
            _client,
            IdentityTokenApiFactory.AdminEmail,
            IdentityTokenApiFactory.AdminPassword);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ForgotPassword_ForUnconfirmedAccount_ShouldAnswerTheSameWithoutSending()
    {
        var (userId, email) = await factory.CreateUnconfirmedUserAsync();

        using var response = await _client.PostAsJsonAsync("/api/v1/auth/forgot-password", new ForgotPasswordRequest(email));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        factory.Emails.SentTo(userId).Should().NotContain(message => message.Kind == PasswordResetEmail.Kind);
    }

    public sealed class EmailConfirmationRequiredApiFactory : IdentityTokenApiFactory
    {
        protected override string DatabaseName => "Sporeo_Identity_EmailConfirmationRequired_Api_Tests";

        protected override IReadOnlyDictionary<string, string> Settings =>
            new Dictionary<string, string>(base.Settings)
            {
                ["Identity:Accounts:EmailConfirmation:Required"] = "true"
            };
    }
}
