// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.Identity.Api.Tests.Infrastructure;
using Sporeo.Identity.Contracts.Accounts;
using Sporeo.Identity.Core.Accounts.Emails;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Core.Sessions;
using Sporeo.Identity.Infrastructure.Persistence;

namespace Sporeo.Identity.Api.Tests.Endpoints;

[Collection(IdentityPostgresCollection.Name)]
public sealed class AccountDeletionTests(AccountDeletionTests.AccountDeletionApiFactory factory)
    : IClassFixture<AccountDeletionTests.AccountDeletionApiFactory>
{
    private const string UserPassword = IdentityTokenApiFactory.UserPassword;

    // Tables of the message transport: the outbox holds the events of the account until the bus delivers them,
    // and the tests stop the bus. The Data Protection keys and the migration history hold no account data.
    private static readonly string[] TablesWithoutAccountData =
        ["outbox_message", "outbox_state", "inbox_state", "data_protection_keys", "__EFMigrationsHistory"];

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task DeleteAccount_WithoutToken_ShouldReturnUnauthorized()
    {
        using var response = await TokenRequests.DeleteAccountAsync(_client, accessToken: null, UserPassword);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task DeleteAccount_WithIncorrectPassword_ShouldKeepTheAccount()
    {
        var (_, email) = await factory.CreateUserAsync();
        var signIn = await TokenRequests.PasswordAsync(_client, email, UserPassword);

        using var response = await TokenRequests.DeleteAccountAsync(_client, signIn.AccessToken, "Wrong1234");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ReadCodeAsync(response)).Should().Be(Errors.Account.IncorrectPassword.Code);
        (await TokenRequests.RefreshAsync(_client, signIn.RefreshToken!))
            .StatusCode.Should().Be(HttpStatusCode.OK, "the account and its sessions stay");
    }

    [Fact]
    public async Task DeleteAccount_WithoutPassword_ShouldReturnValidationProblem()
    {
        var (_, email) = await factory.CreateUserAsync();
        var signIn = await TokenRequests.PasswordAsync(_client, email, UserPassword);

        using var response = await TokenRequests.DeleteAccountAsync(_client, signIn.AccessToken, "");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("password");
    }

    [Fact]
    public async Task DeleteAccount_AfterTooManyIncorrectPasswords_ShouldLockTheAccountOut()
    {
        var (_, email) = await factory.CreateUserAsync();
        var signIn = await TokenRequests.PasswordAsync(_client, email, UserPassword);
        for (var attempt = 1; attempt < AccountDeletionApiFactory.MaxFailedAccessAttempts; attempt++)
        {
            using var _ = await TokenRequests.DeleteAccountAsync(_client, signIn.AccessToken, "Wrong1234");
        }

        using var locked = await TokenRequests.DeleteAccountAsync(_client, signIn.AccessToken, "Wrong1234");
        using var right = await TokenRequests.DeleteAccountAsync(_client, signIn.AccessToken, UserPassword);

        locked.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        right.StatusCode.Should().Be(HttpStatusCode.Forbidden, "the right password does not help during the lockout");
        (await ReadCodeAsync(right)).Should().Be(Errors.SignIn.LockedOut.Code);
        (await TokenRequests.PasswordAsync(_client, email, UserPassword))
            .Error.Should().Be("invalid_grant", "the deletion counts towards the same lockout as the sign-in");
    }

    [Fact]
    public async Task DeleteAccount_ShouldEndEverySessionAndAllowNoSignIn()
    {
        var (userId, email) = await factory.CreateUserAsync();
        var web = await TokenRequests.PasswordAsync(_client, email, UserPassword, SignInClients.Web);
        var mobile = await TokenRequests.PasswordAsync(_client, email, UserPassword, SignInClients.Mobile);

        using var response = await TokenRequests.DeleteAccountAsync(_client, web.AccessToken, UserPassword);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await TokenRequests.PasswordAsync(_client, email, UserPassword)).Error.Should().Be("invalid_grant");
        (await TokenRequests.RefreshAsync(_client, web.RefreshToken!, SignInClients.Web))
            .Error.Should().Be("invalid_grant");
        (await TokenRequests.RefreshAsync(_client, mobile.RefreshToken!, SignInClients.Mobile))
            .Error.Should().Be("invalid_grant");

        var deleted = (await factory.GetOutboxDeletionsAsync(userId)).Should().ContainSingle().Subject;
        deleted.UserId.Should().Be(userId);
        var notice = factory.Emails.SentTo(userId).Should().ContainSingle(message => message.Kind == AccountDeletedEmail.Kind)
            .Subject;
        notice.To.Address.Should().Be(email);
    }

    [Fact]
    public async Task DeleteAccount_ShouldLeaveNoRowOfTheUserInTheIdentityDatabase()
    {
        var (userId, email) = await factory.CreateUserAsync();
        await factory.CreateProfileAsync(userId);
        var signIn = await TokenRequests.PasswordAsync(_client, email, UserPassword);
        await TokenRequests.RefreshAsync(_client, signIn.RefreshToken!);
        (await FindRowsOfAsync(userId, email)).Should().NotBeEmpty("the scan has to find the account before it goes");

        using var response = await TokenRequests.DeleteAccountAsync(_client, signIn.AccessToken, UserPassword);
        // The profile goes when the deletion event is consumed; the bus is stopped in tests.
        await factory.DeleteProfileAsync(userId);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await FindRowsOfAsync(userId, email)).Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteAccount_Twice_ShouldSucceedAndRecordOneEvent()
    {
        // The access token outlives the account, so a repeated request finds nothing to delete.
        var (userId, email) = await factory.CreateUserAsync();
        var signIn = await TokenRequests.PasswordAsync(_client, email, UserPassword);
        using var first = await TokenRequests.DeleteAccountAsync(_client, signIn.AccessToken, UserPassword);

        using var second = await TokenRequests.DeleteAccountAsync(_client, signIn.AccessToken, UserPassword);

        first.StatusCode.Should().Be(HttpStatusCode.NoContent);
        second.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await factory.GetOutboxDeletionsAsync(userId)).Should().ContainSingle();
        factory.Emails.SentTo(userId).Count(message => message.Kind == AccountDeletedEmail.Kind).Should().Be(1);
    }

    [Fact]
    public async Task DeleteAccount_ThenRegisteringTheSameAddress_ShouldCreateANewAccount()
    {
        var (userId, email) = await factory.CreateUserAsync();
        var signIn = await TokenRequests.PasswordAsync(_client, email, UserPassword);
        using var deleted = await TokenRequests.DeleteAccountAsync(_client, signIn.AccessToken, UserPassword);

        using var registered = await _client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterUserRequest(email, UserPassword, "Player Again"));

        registered.StatusCode.Should().Be(HttpStatusCode.Created);
        var response = await registered.Content.ReadFromJsonAsync<RegisteredUserResponse>();
        response!.UserId.Should().NotBe(userId);
        (await TokenRequests.PasswordAsync(_client, email, UserPassword))
            .StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task DeleteAccount_OfTheLastAdministrator_ShouldReturnConflict()
    {
        // The database of this class has the seeded administrator alone.
        var signIn = await TokenRequests.PasswordAsync(
            _client,
            IdentityTokenApiFactory.AdminEmail,
            IdentityTokenApiFactory.AdminPassword);

        using var response = await TokenRequests.DeleteAccountAsync(
            _client,
            signIn.AccessToken,
            IdentityTokenApiFactory.AdminPassword);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ReadCodeAsync(response)).Should().Be(Errors.Account.LastAdministrator.Code);
        (await TokenRequests.RefreshAsync(_client, signIn.RefreshToken!))
            .StatusCode.Should().Be(HttpStatusCode.OK, "the administrator keeps the account and its sessions");
    }

    private static async Task<string?> ReadCodeAsync(HttpResponseMessage response)
    {
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("code").GetString();
    }

    // Scans every column of the identity and profile schemas that can hold the account id, its OpenIddict subject or
    // its e-mail address, so a table added later is covered without changing the test.
    private async Task<IReadOnlyList<string>> FindRowsOfAsync(Guid userId, string email)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var connection = scope.ServiceProvider.GetRequiredService<IdentityDbContext>().Database.GetDbConnection();
        await connection.OpenAsync();

        var columns = new List<(string Schema, string Table, string Column, string Type)>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText =
                "SELECT c.table_schema, c.table_name, c.column_name, c.data_type FROM information_schema.columns c " +
                "JOIN information_schema.tables t ON t.table_schema = c.table_schema AND t.table_name = c.table_name " +
                "WHERE t.table_type = 'BASE TABLE' AND c.table_schema IN ('identity', 'profile') " +
                "AND c.data_type IN ('uuid', 'text', 'character varying')";
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                columns.Add((reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3)));
            }
        }

        var found = new List<string>();
        foreach (var column in columns.Where(column => !TablesWithoutAccountData.Contains(column.Table)))
        {
            await using var command = connection.CreateCommand();
            // ILIKE: SQL Server compared case-insensitively, and the normalized e-mail address is stored upper case.
            command.CommandText = column.Type == "uuid"
                ? $"SELECT COUNT(*) FROM \"{column.Schema}\".\"{column.Table}\" WHERE \"{column.Column}\" = @id"
                : $"SELECT COUNT(*) FROM \"{column.Schema}\".\"{column.Table}\" " +
                  $"WHERE \"{column.Column}\" = @subject OR \"{column.Column}\" ILIKE @email";
            if (column.Type == "uuid")
            {
                AddParameter(command, "id", userId);
            }
            else
            {
                AddParameter(command, "subject", userId.ToString());
                AddParameter(command, "email", $"%{email}%");
            }

            if ((long)(await command.ExecuteScalarAsync())! > 0)
            {
                found.Add($"{column.Schema}.{column.Table}.{column.Column}");
            }
        }

        return found;
    }

    private static void AddParameter(DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }

    public sealed class AccountDeletionApiFactory : IdentityTokenApiFactory
    {
        public const int MaxFailedAccessAttempts = 3;

        protected override string DatabaseName => "Sporeo_Identity_AccountDeletion_Api_Tests";

        protected override IReadOnlyDictionary<string, string> Settings =>
            new Dictionary<string, string>(base.Settings)
            {
                ["Identity:Accounts:Lockout:MaxFailedAccessAttempts"] = MaxFailedAccessAttempts.ToString()
            };
    }
}
