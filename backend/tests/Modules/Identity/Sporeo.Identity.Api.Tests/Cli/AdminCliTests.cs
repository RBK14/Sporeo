using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.Identity.Api.Cli;
using Sporeo.Identity.Api.Tests.Infrastructure;
using Sporeo.Identity.Contracts.Accounts;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Administrators.Emails;
using Sporeo.Identity.Core.Sessions;

namespace Sporeo.Identity.Api.Tests.Cli;

/// <summary>
/// Runs the administrator commands against the services of the test host, which compose the same use cases and
/// stores as the CLI host, and checks their effect through the token endpoint.
/// </summary>
[Collection(IdentitySqlServerCollection.Name)]
public sealed class AdminCliTests(IdentityTokenApiFactory factory)
{
    private const string AdminPassword = "NewAdmin123!";

    private readonly HttpClient _client = factory.CreateClient();
    private readonly StringWriter _output = new();

    [Fact]
    public async Task CreateAdmin_ShouldLetTheOwnerSetThePasswordAndSignInAsAdministratorOnTheWebOnly()
    {
        var email = NewEmail();

        var exitCode = await RunAsync(AdminCliCommandKind.CreateAdmin, email, "Ops");

        exitCode.Should().Be(AdminCliRunner.Success);
        var userId = await FindUserIdAsync(email);
        _output.ToString().Should().Contain(userId.ToString()).And.NotContain(email);
        (await TokenRequests.PasswordAsync(_client, email, AdminPassword)).Error.Should().Be("invalid_grant");

        var (linkUserId, token) = factory.Emails.ReadLink(userId, AdministratorInvitationEmail.Kind);
        using var reset = await _client.PostAsJsonAsync(
            "/api/v1/auth/reset-password",
            new ResetPasswordRequest(linkUserId, token, AdminPassword));
        reset.StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await TokenRequests.PasswordAsync(_client, email, AdminPassword, SignInClients.Web)).Roles()
            .Should().BeEquivalentTo([Roles.Admin, Roles.User]);
        (await TokenRequests.PasswordAsync(_client, email, AdminPassword, SignInClients.Mobile)).Roles()
            .Should().BeEquivalentTo([Roles.User]);
        (await factory.GetOutboxRegistrationsAsync(userId)).Should().ContainSingle()
            .Which.DisplayName.Should().Be("Ops");
    }

    [Fact]
    public async Task CreateAdmin_ForTakenAddress_ShouldFailWithoutSending()
    {
        var (userId, email) = await factory.CreateUserAsync();

        var exitCode = await RunAsync(AdminCliCommandKind.CreateAdmin, email, "Ops");

        exitCode.Should().Be(AdminCliRunner.Failure);
        factory.Emails.SentTo(userId).Should().BeEmpty();
        (await TokenRequests.PasswordAsync(_client, email, IdentityTokenApiFactory.UserPassword, SignInClients.Web)).Roles()
            .Should().NotContain(Roles.Admin);
    }

    [Fact]
    public async Task GrantAdmin_ShouldAddTheRoleOnTheNextRefreshOfTheWebSession()
    {
        var (_, email) = await factory.CreateUserAsync();
        var signIn = await TokenRequests.PasswordAsync(_client, email, IdentityTokenApiFactory.UserPassword, SignInClients.Web);
        signIn.Roles().Should().NotContain(Roles.Admin);

        var exitCode = await RunAsync(AdminCliCommandKind.GrantAdmin, email);

        exitCode.Should().Be(AdminCliRunner.Success);
        (await TokenRequests.RefreshAsync(_client, signIn.RefreshToken!, SignInClients.Web)).Roles()
            .Should().Contain(Roles.Admin);
    }

    [Fact]
    public async Task GrantAdmin_ForUnknownAddress_ShouldFail()
    {
        var exitCode = await RunAsync(AdminCliCommandKind.GrantAdmin, NewEmail());

        exitCode.Should().Be(AdminCliRunner.Failure);
        _output.ToString().Should().Contain("No account");
    }

    [Fact]
    public async Task RevokeAdmin_ShouldRemoveTheRoleAndEndEverySession()
    {
        var (_, email) = await factory.CreateUserAsync(Roles.Admin, Roles.User);
        var signIn = await TokenRequests.PasswordAsync(_client, email, IdentityTokenApiFactory.UserPassword, SignInClients.Web);
        signIn.Roles().Should().Contain(Roles.Admin);

        var exitCode = await RunAsync(AdminCliCommandKind.RevokeAdmin, email);

        exitCode.Should().Be(AdminCliRunner.Success);
        (await TokenRequests.RefreshAsync(_client, signIn.RefreshToken!, SignInClients.Web)).Error.Should().Be("invalid_grant");
        (await TokenRequests.PasswordAsync(_client, email, IdentityTokenApiFactory.UserPassword, SignInClients.Web)).Roles()
            .Should().BeEquivalentTo([Roles.User]);
    }

    private Task<int> RunAsync(AdminCliCommandKind kind, string email, string? displayName = null) =>
        AdminCliRunner.RunAsync(factory.Services, new AdminCliCommand(kind, email, displayName), _output);

    private async Task<Guid> FindUserIdAsync(string email)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var account = await scope.ServiceProvider.GetRequiredService<IAccountService>().FindByEmailAsync(email);

        return account!.Id;
    }

    private static string NewEmail() => $"admin-{Guid.NewGuid():N}@sporeo.local";
}
