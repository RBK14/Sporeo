// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Sporeo.Fixtures.Application.Abstractions;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

/// <summary>
/// Checks the classifier against the real errors PostgreSQL raises, not against hand-built exceptions.
/// </summary>
[Collection(FixturesPostgresCollection.Name)]
public sealed class DatabaseExceptionClassifierPostgresTests
{
    private const string DatabaseName = "sporeo_fixtures_classifier_tests";

    [Fact]
    public async Task IsUniqueConstraintViolation_ShouldBeTrue_ForDuplicateProviderIdentityFromSaveChanges()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_ef");
        var classifier = provider.GetRequiredService<IDatabaseExceptionClassifier>();

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            db.Add(Sport.Create("Football", TestProviders.Ref("sport-1", "provider")).Value);
            await db.SaveChangesAsync();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            db.Add(Sport.Create("Football again", TestProviders.Ref("sport-1", "provider")).Value);

            var thrown = (await FluentActions.Awaiting(() => db.SaveChangesAsync())
                .Should().ThrowAsync<DbUpdateException>()).Which;

            thrown.InnerException.Should().BeOfType<PostgresException>()
                .Which.SqlState.Should().Be(PostgresErrorCodes.UniqueViolation);
            classifier.IsUniqueConstraintViolation(thrown).Should().BeTrue();
        }
    }

    [Fact]
    public async Task IsUniqueConstraintViolation_ShouldBeTrue_ForDuplicateKeyFromRawSql()
    {
        var databaseName = $"{DatabaseName}_raw";
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync(databaseName);
        var classifier = provider.GetRequiredService<IDatabaseExceptionClassifier>();

        await using var connection = new NpgsqlConnection(FixturesPostgresTestDatabase.CreateConnectionString(databaseName));
        await connection.OpenAsync();

        var id = Guid.NewGuid();
        await InsertSportAsync(connection, id);

        var act = () => InsertSportAsync(connection, id);

        var thrown = (await act.Should().ThrowAsync<PostgresException>()).Which;
        thrown.SqlState.Should().Be(PostgresErrorCodes.UniqueViolation);
        classifier.IsUniqueConstraintViolation(thrown).Should().BeTrue();
    }

    [Fact]
    public async Task IsUniqueConstraintViolation_ShouldBeFalse_ForOtherDatabaseErrors()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_other");
        var classifier = provider.GetRequiredService<IDatabaseExceptionClassifier>();

        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();

        // A foreign key violation (23503) is a database error, but not a retriable duplicate.
        db.Add(Fixture.CreateManually(SportId.New(), null, null, "Orphan", DateTimeOffset.UtcNow.AddDays(1)).Value);
        var thrown = (await FluentActions.Awaiting(() => db.SaveChangesAsync())
            .Should().ThrowAsync<DbUpdateException>()).Which;

        thrown.InnerException.Should().BeOfType<PostgresException>()
            .Which.SqlState.Should().Be(PostgresErrorCodes.ForeignKeyViolation);
        classifier.IsUniqueConstraintViolation(thrown).Should().BeFalse();
        classifier.IsUniqueConstraintViolation(new InvalidOperationException("not a database error")).Should().BeFalse();
    }

    private static async Task InsertSportAsync(NpgsqlConnection connection, Guid id)
    {
        await using var command = new NpgsqlCommand("""
            INSERT INTO sports (id, name, external_provider_key, external_provider_id, created_on, is_deleted)
            VALUES (@id, 'Raw sport ' || @id::text, 'provider', 'raw-1', now(), false)
            """, connection);
        command.Parameters.AddWithValue("id", id);
        await command.ExecuteNonQueryAsync();
    }
}
