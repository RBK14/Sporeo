// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Data.Common;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;
using Sporeo.Identity.Core.Profiles.Model;
using Sporeo.Identity.Infrastructure.Profiles;
using Sporeo.Identity.Infrastructure.Profiles.Persistence;
using Sporeo.Identity.Infrastructure.Tests.Persistence;
using Sporeo.Testing.Postgres;

namespace Sporeo.Identity.Infrastructure.Tests.Profiles;

/// <summary>
/// Runs the profile repository on PostgreSQL, where the primary key settles a concurrent create as in production.
/// </summary>
[Collection(IdentityPostgresCollection.Name)]
public sealed class UserProfileRepositoryPostgresTests : IAsyncLifetime
{
    private const string DatabaseName = "Sporeo_Identity_Profiles_Tests";
    private static readonly DateTimeOffset CreatedAt = new(2026, 10, 20, 12, 0, 0, TimeSpan.Zero);

    // Read only after InitializeAsync has started the container, so it is a property, not a field initializer.
    private static string ConnectionString => PostgresTestDatabase.CreateConnectionString(DatabaseName);

    public async Task InitializeAsync()
    {
        await PostgresTestDatabase.PrepareDatabaseAsync(DatabaseName);

        await using var dbContext = CreateDbContext();
        await dbContext.Database.MigrateAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Migration_ShouldCreateTheTableAndHistoryInProfileSchema()
    {
        await using var dbContext = CreateDbContext();

        (await dbContext.Database.GetAppliedMigrationsAsync()).Should().ContainSingle()
            .Which.Should().EndWith("_InitialCreate");
        (await CountAsync("SELECT COUNT(*) FROM information_schema.tables " +
                          "WHERE table_schema = 'profile' AND table_name IN ('user_profiles', '__EFMigrationsHistory')"))
            .Should().Be(2);
    }

    [Fact]
    public async Task TryCreateAsync_ShouldCreateTheProfile()
    {
        var profile = NewProfile();

        (await TryCreateAsync(profile)).Should().BeTrue();

        await using var dbContext = CreateDbContext();
        var found = await new UserProfileRepository(dbContext).FindAsync(profile.UserId);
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
        (await new UserProfileRepository(dbContext).FindAsync(profile.UserId))!.DisplayName.Should().Be("Player One");
    }

    [Fact]
    public async Task TryCreateAsync_WhenAnotherDeliveryCreatesItConcurrently_ShouldReturnFalse()
    {
        // The other delivery inserts the profile right after this one has checked that it does not exist,
        // so only the primary key catches the duplicate.
        var profile = NewProfile();
        var concurrentInsert = new InsertAfterFirstQueryInterceptor(ConnectionString, profile.UserId);

        await using var dbContext = CreateDbContext(concurrentInsert);
        var created = await new UserProfileRepository(dbContext).TryCreateAsync(profile);

        created.Should().BeFalse();
        concurrentInsert.Inserted.Should().BeTrue();
        (await CountAsync($"SELECT COUNT(*) FROM profile.user_profiles WHERE user_id = '{profile.UserId}'")).Should().Be(1);
    }

    [Fact]
    public async Task UpdateDisplayNameAsync_ShouldChangeNameAndTime()
    {
        var profile = NewProfile();
        await TryCreateAsync(profile);
        var updatedAt = CreatedAt.AddHours(1);

        await using (var dbContext = CreateDbContext())
        {
            var updated = await new UserProfileRepository(dbContext).UpdateDisplayNameAsync(profile.UserId, "New Name", updatedAt);
            updated!.DisplayName.Should().Be("New Name");
        }

        await using var readContext = CreateDbContext();
        var found = await new UserProfileRepository(readContext).FindAsync(profile.UserId);
        found!.DisplayName.Should().Be("New Name");
        found.UpdatedAt.Should().Be(updatedAt);
        found.CreatedAt.Should().Be(CreatedAt);
    }

    [Fact]
    public async Task UpdateDisplayNameAsync_WhenProfileDoesNotExist_ShouldReturnNull()
    {
        await using var dbContext = CreateDbContext();

        var updated = await new UserProfileRepository(dbContext).UpdateDisplayNameAsync(Guid.NewGuid(), "Name", CreatedAt);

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
        var repository = new UserProfileRepository(dbContext);

        (await repository.DeleteAsync(profile.UserId)).Should().BeTrue();
        (await repository.FindAsync(profile.UserId)).Should().BeNull();
        (await repository.FindAsync(other.UserId)).Should().NotBeNull();
    }

    [Fact]
    public async Task DeleteAsync_WhenProfileDoesNotExist_ShouldReturnFalse()
    {
        await using var dbContext = CreateDbContext();

        (await new UserProfileRepository(dbContext).DeleteAsync(Guid.NewGuid())).Should().BeFalse();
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
        return await new UserProfileRepository(dbContext).TryCreateAsync(profile);
    }

    private ProfileDbContext CreateDbContext(params IInterceptor[] interceptors)
    {
        var options = new DbContextOptionsBuilder<ProfileDbContext>();
        options.UsePostgres(ConnectionString, ProfileDbContext.SchemaName);
        options.AddInterceptors(interceptors);

        return new ProfileDbContext(options.Options);
    }

    private async Task<int> CountAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);

        // COUNT(*) is a bigint in PostgreSQL.
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    /// <summary>
    /// Inserts the profile through a connection of its own once the repository has run its existence check.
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

                await using var connection = new NpgsqlConnection(connectionString);
                await connection.OpenAsync(cancellationToken);
                await using var insert = new NpgsqlCommand(
                    """
                    INSERT INTO profile.user_profiles (user_id, display_name, created_at, updated_at)
                    VALUES (@userId, 'Other Delivery', now(), now())
                    """,
                    connection);
                insert.Parameters.AddWithValue("userId", userId);
                await insert.ExecuteNonQueryAsync(cancellationToken);
            }

            return result;
        }
    }
}
