using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.Identity.AdminCli;
using Sporeo.Identity.Api.Tests.Infrastructure;
using Sporeo.Identity.Contracts.Accounts;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Administrators.Emails;
using Sporeo.Identity.Core.Sessions;
using Sporeo.Identity.Infrastructure.Persistence;
using Sporeo.Identity.Infrastructure.Profiles.Persistence;

namespace Sporeo.Identity.Api.Tests.Cli;

/// <summary>
/// Runs the administrator commands on the composition of the CLI host, over the database of the test API, and checks
/// their effect through the token endpoint of the API.
/// </summary>
[Collection(IdentitySqlServerCollection.Name)]
public sealed class AdminCliTests(IdentityTokenApiFactory factory) : IAsyncLifetime
{
    private const string AdminPassword = "NewAdmin123!";

    // A database user with the rights of the CLI in production: it reads and writes rows but changes no schema.
    private const string CliDatabaseUser = "sporeo_admin_cli";

    // CREATE TABLE permission denied in database.
    private const int PermissionDeniedError = 262;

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

    // Every command runs under a database user without DDL rights, so none of them may need to change the schema.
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

    // Proves that the user of the test above really cannot change the schema, so its passing means something.
    [Fact]
    public async Task CliDatabaseUser_ShouldBeRefusedDdl()
    {
        await using var cli = await CreateCliWithoutDdlRightsAsync();
        await using var scope = cli.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

        var createTable = () => dbContext.Database.ExecuteSqlRawAsync("CREATE TABLE [dbo].[NoDdl] ([Id] int NOT NULL)");

        (await createTable.Should().ThrowAsync<SqlException>()).Which.Number.Should().Be(PermissionDeniedError);
    }

    private async Task<ServiceProvider> CreateCliWithoutDdlRightsAsync()
    {
        await using (var connection = new SqlConnection(factory.ConnectionString))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = $"""
                IF DATABASE_PRINCIPAL_ID(N'{CliDatabaseUser}') IS NULL
                BEGIN
                    CREATE USER [{CliDatabaseUser}] WITHOUT LOGIN;
                    ALTER ROLE [db_datareader] ADD MEMBER [{CliDatabaseUser}];
                    ALTER ROLE [db_datawriter] ADD MEMBER [{CliDatabaseUser}];
                END
                """;
            await command.ExecuteNonQueryAsync();
        }

        // Without pooling every connection is new, so the impersonation never meets a pooled connection being reset.
        var connectionString = new SqlConnectionStringBuilder(factory.ConnectionString) { Pooling = false }.ConnectionString;

        return factory.CreateAdminCliServices(
            services =>
            {
                var interceptor = new ImpersonatingConnectionInterceptor(CliDatabaseUser);
                services.ConfigureDbContext<IdentityDbContext>(options => options.AddInterceptors(interceptor));
                services.ConfigureDbContext<ProfileDbContext>(options => options.AddInterceptors(interceptor));
            },
            new Dictionary<string, string?> { ["ConnectionStrings:identity-db"] = connectionString });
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

    // Switches every connection of the context to the database user once it opens.
    private sealed class ImpersonatingConnectionInterceptor(string user) : DbConnectionInterceptor
    {
        public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
        {
            using var command = CreateCommand(connection);
            command.ExecuteNonQuery();
        }

        public override async Task ConnectionOpenedAsync(
            DbConnection connection,
            ConnectionEndEventData eventData,
            CancellationToken cancellationToken = default)
        {
            await using var command = CreateCommand(connection);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        private DbCommand CreateCommand(DbConnection connection)
        {
            var command = connection.CreateCommand();
            command.CommandText = $"EXECUTE AS USER = N'{user}'";
            return command;
        }
    }
}
