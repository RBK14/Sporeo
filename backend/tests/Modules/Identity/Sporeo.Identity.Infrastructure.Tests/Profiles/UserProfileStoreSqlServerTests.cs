using System.Data.Common;
using FluentAssertions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Sporeo.Identity.Core.Profiles.Model;
using Sporeo.Identity.Infrastructure.Profiles;
using Sporeo.Identity.Infrastructure.Profiles.Persistence;
using Sporeo.Identity.Infrastructure.Tests.Persistence;
using Sporeo.Testing.SqlServer;

namespace Sporeo.Identity.Infrastructure.Tests.Profiles;

/// <summary>
/// Runs the profile store on SQL Server, where the primary key settles a concurrent create as in production.
/// </summary>
[Collection(IdentitySqlServerCollection.Name)]
public sealed class UserProfileStoreSqlServerTests : IAsyncLifetime
{
    private const string DatabaseName = "Sporeo_Identity_Profiles_Tests";
    private static readonly DateTimeOffset CreatedAt = new(2026, 10, 20, 12, 0, 0, TimeSpan.Zero);

    private readonly string _connectionString = SqlServerTestDatabase.CreateConnectionString(DatabaseName);

    public async Task InitializeAsync()
    {
        await SqlServerTestDatabase.EnsureAvailableAsync();
        await SqlServerTestDatabase.RecreateDatabaseAsync(DatabaseName);

        await using var dbContext = CreateDbContext();
        await dbContext.Database.MigrateAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Migration_ShouldCreateTheTableAndHistoryInProfileSchema()
    {
        await using var dbContext = CreateDbContext();

        (await dbContext.Database.GetAppliedMigrationsAsync()).Should().ContainSingle()
            .Which.Should().EndWith("_InitialProfile");
        (await CountAsync("SELECT COUNT(*) FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id " +
                          "WHERE s.name = 'profile' AND t.name IN ('UserProfiles', '__EFMigrationsHistory')"))
            .Should().Be(2);
    }

    [Fact]
    public async Task TryCreateAsync_ShouldCreateTheProfile()
    {
        var profile = NewProfile();

        (await TryCreateAsync(profile)).Should().BeTrue();

        await using var dbContext = CreateDbContext();
        var found = await new UserProfileStore(dbContext).FindAsync(profile.UserId);
        found.Should().BeEquivalentTo(profile);
    }

    [Fact]
    public async Task TryCreateAsync_WhenProfileExists_ShouldKeepItUnchanged()
    {
        var profile = NewProfile();
        await TryCreateAsync(profile);

        var duplicate = NewProfile(profile.UserId, "Someone Else");

        (await TryCreateAsync(duplicate)).Should().BeFalse();
        await using var dbContext = CreateDbContext();
        (await new UserProfileStore(dbContext).FindAsync(profile.UserId))!.DisplayName.Should().Be("Player One");
    }

    [Fact]
    public async Task TryCreateAsync_WhenAnotherDeliveryCreatesItConcurrently_ShouldReturnFalse()
    {
        // The other delivery inserts the profile right after this one has checked that it does not exist,
        // so only the primary key catches the duplicate.
        var profile = NewProfile();
        var concurrentInsert = new InsertAfterFirstQueryInterceptor(_connectionString, profile.UserId);

        await using var dbContext = CreateDbContext(concurrentInsert);
        var created = await new UserProfileStore(dbContext).TryCreateAsync(profile);

        created.Should().BeFalse();
        concurrentInsert.Inserted.Should().BeTrue();
        (await CountAsync($"SELECT COUNT(*) FROM profile.UserProfiles WHERE UserId = '{profile.UserId}'")).Should().Be(1);
    }

    [Fact]
    public async Task UpdateDisplayNameAsync_ShouldChangeNameAndTime()
    {
        var profile = NewProfile();
        await TryCreateAsync(profile);
        var updatedAt = CreatedAt.AddHours(1);

        await using (var dbContext = CreateDbContext())
        {
            var updated = await new UserProfileStore(dbContext).UpdateDisplayNameAsync(profile.UserId, "New Name", updatedAt);
            updated!.DisplayName.Should().Be("New Name");
        }

        await using var readContext = CreateDbContext();
        var found = await new UserProfileStore(readContext).FindAsync(profile.UserId);
        found!.DisplayName.Should().Be("New Name");
        found.UpdatedAt.Should().Be(updatedAt);
        found.CreatedAt.Should().Be(CreatedAt);
    }

    [Fact]
    public async Task UpdateDisplayNameAsync_WhenProfileDoesNotExist_ShouldReturnNull()
    {
        await using var dbContext = CreateDbContext();

        var updated = await new UserProfileStore(dbContext).UpdateDisplayNameAsync(Guid.NewGuid(), "Name", CreatedAt);

        updated.Should().BeNull();
    }

    [Fact]
    public async Task DeleteAsync_ShouldDeleteOnlyThatProfile()
    {
        var profile = NewProfile();
        var other = NewProfile();
        await TryCreateAsync(profile);
        await TryCreateAsync(other);

        await using var dbContext = CreateDbContext();
        var store = new UserProfileStore(dbContext);

        (await store.DeleteAsync(profile.UserId)).Should().BeTrue();
        (await store.FindAsync(profile.UserId)).Should().BeNull();
        (await store.FindAsync(other.UserId)).Should().NotBeNull();
    }

    [Fact]
    public async Task DeleteAsync_WhenProfileDoesNotExist_ShouldReturnFalse()
    {
        await using var dbContext = CreateDbContext();

        (await new UserProfileStore(dbContext).DeleteAsync(Guid.NewGuid())).Should().BeFalse();
    }

    private static UserProfile NewProfile(Guid? userId = null, string displayName = "Player One") => new()
    {
        UserId = userId ?? Guid.NewGuid(),
        DisplayName = displayName,
        CreatedAt = CreatedAt,
        UpdatedAt = CreatedAt
    };

    private async Task<bool> TryCreateAsync(UserProfile profile)
    {
        await using var dbContext = CreateDbContext();
        return await new UserProfileStore(dbContext).TryCreateAsync(profile);
    }

    private ProfileDbContext CreateDbContext(params IInterceptor[] interceptors)
    {
        var options = new DbContextOptionsBuilder<ProfileDbContext>();
        options.ConfigureProfileSqlServer(_connectionString);
        options.AddInterceptors(interceptors);

        return new ProfileDbContext(options.Options);
    }

    private async Task<int> CountAsync(string sql)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);

        return (int)(await command.ExecuteScalarAsync())!;
    }

    /// <summary>
    /// Inserts the profile through a connection of its own once the store has run its existence check.
    /// </summary>
    private sealed class InsertAfterFirstQueryInterceptor(string connectionString, Guid userId) : DbCommandInterceptor
    {
        public bool Inserted { get; private set; }

        public override async ValueTask<DbDataReader> ReaderExecutedAsync(
            DbCommand command,
            CommandExecutedEventData eventData,
            DbDataReader result,
            CancellationToken cancellationToken = default)
        {
            if (!Inserted)
            {
                Inserted = true;

                await using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync(cancellationToken);
                await using var insert = new SqlCommand(
                    "INSERT INTO profile.UserProfiles (UserId, DisplayName, CreatedAt, UpdatedAt) " +
                    "VALUES (@userId, N'Other Delivery', SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET())",
                    connection);
                insert.Parameters.AddWithValue("@userId", userId);
                await insert.ExecuteNonQueryAsync(cancellationToken);
            }

            return result;
        }
    }
}
