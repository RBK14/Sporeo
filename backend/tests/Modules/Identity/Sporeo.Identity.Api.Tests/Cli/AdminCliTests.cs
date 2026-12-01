// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Sporeo.Identity.AdminCli;
using Sporeo.Identity.Api.Tests.Infrastructure;
using Sporeo.Identity.Contracts.Accounts;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Administrators.Emails;
using Sporeo.Identity.Core.Sessions;
using Sporeo.Identity.Infrastructure.Persistence;

namespace Sporeo.Identity.Api.Tests.Cli;

/// <summary>
/// Runs the administrator commands on the composition of the CLI host, over the database of the test API, and checks
/// their effect through the token endpoint of the API.
/// </summary>
[Collection(IdentityPostgresCollection.Name)]
public sealed class AdminCliTests(IdentityTokenApiFactory factory) : IAsyncLifetime
{
    private const string AdminPassword = "NewAdmin123!";

    // A database role with the rights of the CLI in production: it reads and writes rows but changes no schema.
    private const string CliDatabaseUser = "sporeo_admin_cli";
    private const string CliDatabasePassword = "cli-test-password";

    private readonly HttpClient _client = factory.CreateClient();
    private readonly StringWriter _output = new();
    private readonly ServiceProvider _cli = factory.CreateAdminCliServices();

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _cli.DisposeAsync();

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

    // Every command runs under a database role without DDL rights, so none of them may need to change the schema.
    [Fact]
    public async Task Commands_ShouldNeedNoDdlRights()
    {
        await using var cli = await CreateCliWithoutDdlRightsAsync();
        var email = NewEmail();

        (await RunAsync(cli, AdminCliCommandKind.CreateAdmin, email, "Ops")).Should().Be(AdminCliRunner.Success, _output.ToString());
        (await RunAsync(cli, AdminCliCommandKind.RevokeAdmin, email)).Should().Be(AdminCliRunner.Success, _output.ToString());
        (await RunAsync(cli, AdminCliCommandKind.GrantAdmin, email)).Should().Be(AdminCliRunner.Success, _output.ToString());

        var userId = await FindUserIdAsync(email);
        (await factory.GetOutboxRegistrationsAsync(userId)).Should().ContainSingle();
    }

    // Proves that the role of the test above really cannot change the schema, so its passing means something.
    [Fact]
    public async Task CliDatabaseUser_ShouldBeRefusedDdl()
    {
        await using var cli = await CreateCliWithoutDdlRightsAsync();
        await using var scope = cli.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

        var createTable = () => dbContext.Database.ExecuteSqlRawAsync("CREATE TABLE identity.no_ddl (id int NOT NULL)");

        (await createTable.Should().ThrowAsync<PostgresException>()).Which.SqlState
            .Should().Be(PostgresErrorCodes.InsufficientPrivilege);
    }

    private async Task<ServiceProvider> CreateCliWithoutDdlRightsAsync()
    {
        var owner = new NpgsqlConnectionStringBuilder(factory.ConnectionString);

        await using (var connection = new NpgsqlConnection(owner.ConnectionString))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();

            // Roles belong to the whole server, which the test classes of a process share, so the role is created
            // only when missing. Its grants belong to the database, which every run recreates, so they are repeated.
            command.CommandText = $"""
                DO $$
                BEGIN
                    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = '{CliDatabaseUser}') THEN
                        CREATE ROLE {CliDatabaseUser} LOGIN PASSWORD '{CliDatabasePassword}';
                    END IF;
                END
                $$;
                GRANT CONNECT ON DATABASE "{owner.Database!.Replace("\"", "\"\"")}" TO {CliDatabaseUser};
                GRANT USAGE ON SCHEMA identity, profile TO {CliDatabaseUser};
                GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA identity, profile TO {CliDatabaseUser};
                GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA identity, profile TO {CliDatabaseUser};
                """;
            await command.ExecuteNonQueryAsync();
        }

        // The pool stays on: the pooled connections of the role are cleared with the others when a test class
        // recreates its database, and a role that never had DDL rights has no session state to leak between uses.
        var cli = new NpgsqlConnectionStringBuilder(owner.ConnectionString)
        {
            Username = CliDatabaseUser,
            Password = CliDatabasePassword
        };

        return factory.CreateAdminCliServices(
            settings: new Dictionary<string, string?> { ["ConnectionStrings:identity-db"] = cli.ConnectionString });
    }

    private Task<int> RunAsync(AdminCliCommandKind kind, string email, string? displayName = null) =>
        RunAsync(_cli, kind, email, displayName);

    private Task<int> RunAsync(IServiceProvider cli, AdminCliCommandKind kind, string email, string? displayName = null) =>
        AdminCliRunner.RunAsync(cli, new AdminCliCommand(kind, email, displayName), _output);

    private async Task<Guid> FindUserIdAsync(string email)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var account = await scope.ServiceProvider.GetRequiredService<IAccountService>().FindByEmailAsync(email);

        return account!.Id;
    }

    private static string NewEmail() => $"admin-{Guid.NewGuid():N}@sporeo.local";
}
