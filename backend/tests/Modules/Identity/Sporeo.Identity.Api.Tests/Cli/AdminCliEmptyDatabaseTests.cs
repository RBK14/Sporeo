// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.Identity.AdminCli;
using Sporeo.Identity.Api.Tests.Infrastructure;
using Sporeo.Identity.Contracts.Accounts;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Administrators.Emails;
using Sporeo.Identity.Core.Sessions;

namespace Sporeo.Identity.Api.Tests.Cli;

/// <summary>
/// A database with the seed disabled, as in production: the CLI alone creates the first administrator.
/// </summary>
[Collection(IdentityPostgresCollection.Name)]
public sealed class AdminCliEmptyDatabaseTests(AdminCliEmptyDatabaseTests.UnseededApiFactory factory)
    : IClassFixture<AdminCliEmptyDatabaseTests.UnseededApiFactory>
{
    private const string Email = "first-admin@sporeo.local";
    private const string Password = "FirstAdmin123!";

    // One test, because it starts from the empty database and leaves an administrator behind.
    [Fact]
    public async Task FirstAdministrator_ShouldBeCreatedByTheCliAlone_AndKeepItsRole()
    {
        var client = factory.CreateClient();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            (await scope.ServiceProvider.GetRequiredService<IAccountService>()
                .FindByEmailAsync(IdentityTokenApiFactory.AdminEmail)).Should().BeNull("the seed is disabled");
        }

        var created = await RunAsync(AdminCliCommandKind.CreateAdmin, Email, "Ops");
        created.Should().Be(AdminCliRunner.Success);

        var userId = factory.Emails.Sent.Single(message => message.Kind == AdministratorInvitationEmail.Kind).To.UserId;
        var (_, token) = factory.Emails.ReadLink(userId, AdministratorInvitationEmail.Kind);
        using var reset = await client.PostAsJsonAsync(
            "/api/v1/auth/reset-password",
            new ResetPasswordRequest(userId, token, Password));
        reset.StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await TokenRequests.PasswordAsync(client, Email, Password, SignInClients.Web)).Roles()
            .Should().Contain(Roles.Admin);

        var revoked = await RunAsync(AdminCliCommandKind.RevokeAdmin, Email);

        revoked.Should().Be(AdminCliRunner.Failure);
        (await TokenRequests.PasswordAsync(client, Email, Password, SignInClients.Web)).Roles()
            .Should().Contain(Roles.Admin);
    }

    private async Task<int> RunAsync(AdminCliCommandKind kind, string email, string? displayName = null)
    {
        await using var cli = factory.CreateAdminCliServices();

        return await AdminCliRunner.RunAsync(cli, new AdminCliCommand(kind, email, displayName), TextWriter.Null);
    }

    public sealed class UnseededApiFactory : IdentityTokenApiFactory
    {
        protected override string DatabaseName => "Sporeo_Identity_AdminCli_Tests";

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["Identity:Seed:Enabled"] = "false"
        };
    }
}
