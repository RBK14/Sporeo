// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Quartz;
using Sporeo.Fixtures.Migrator;
using Sporeo.Testing.Postgres;

namespace Sporeo.Fixtures.Migrator.Tests;

/// <summary>
/// Runs the Quartz part of the migrator against PostgreSQL, then starts a real scheduler with the production
/// store settings, whose schema validation refuses a database the migration did not bring up to date.
/// </summary>
[Collection(MigratorPostgresCollection.Name)]
public sealed class QuartzSchemaInitializerPostgresTests : IAsyncLifetime
{
    private const string DatabaseName = "Sporeo_Fixtures_Quartz_Schema_Tests";
    // The SCHED_NAME of the stored rows; each scheduler is shut down before the next one starts with the same name.
    private const string SchedulerName = "quartz-schema-tests";

    // The columns Quartz.NET 4.2 to 4.6 added, which 4.6 probes at startup.
    private static readonly (string Table, string Column)[] UpgradedColumns =
    [
        ("qrtz_triggers", "continues_trigger_name"),
        ("qrtz_triggers", "continues_trigger_group"),
        ("qrtz_triggers", "continuation_condition"),
        ("qrtz_triggers", "overlap_policy"),
        ("qrtz_triggers", "pause_reason"),
        ("qrtz_triggers", "paused_by"),
        ("qrtz_triggers", "paused_at"),
        ("qrtz_triggers", "misfire_threshold"),
        ("qrtz_fired_triggers", "progress"),
        ("qrtz_fired_triggers", "progress_message"),
        ("qrtz_fired_triggers", "interrupt_requested_time"),
        ("qrtz_paused_trigger_grps", "pause_reason"),
        ("qrtz_paused_trigger_grps", "paused_by"),
        ("qrtz_paused_trigger_grps", "paused_at"),
        ("qrtz_paused_job_grps", "pause_reason"),
        ("qrtz_paused_job_grps", "paused_by"),
        ("qrtz_paused_job_grps", "paused_at"),
        ("qrtz_scheduler_state", "quartz_version"),
    ];

    private static readonly string ConnectionString = PostgresTestDatabase.CreateConnectionString(DatabaseName);

    public async Task InitializeAsync()
    {
        await PostgresTestDatabase.PrepareDatabaseAsync(DatabaseName);

        // PrepareDatabaseAsync only drops the database, and the schema script needs an existing one to run in.
        await ExecuteAsync(PostgresTestDatabase.CreateConnectionString("postgres"), $"CREATE DATABASE \"{DatabaseName}\"");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task EmbeddedScripts_ShouldAllBeReadable()
    {
        foreach (var script in DatabaseInitializer.QuartzUpgradeScripts.Prepend(DatabaseInitializer.QuartzSchemaScript))
        {
            (await DatabaseInitializer.ReadEmbeddedScriptAsync(script)).Should().NotBeNullOrWhiteSpace(script);
        }
    }

    [Fact]
    public async Task EmptyDatabase_ShouldGetTheCurrentSchemaAndStartTheScheduler()
    {
        await DatabaseInitializer.InitializeQuartzDatabaseAsync(ConnectionString, NullLogger.Instance);

        await AssertColumnsExistAsync();
        await StartSchedulerAsync();
    }

    [Fact]
    public async Task RunTwice_ShouldSucceedAndKeepTheStoredJobs()
    {
        await DatabaseInitializer.InitializeQuartzDatabaseAsync(ConnectionString, NullLogger.Instance);
        var trigger = await StartSchedulerAsync();

        await DatabaseInitializer.InitializeQuartzDatabaseAsync(ConnectionString, NullLogger.Instance);

        await AssertColumnsExistAsync();
        (await StartSchedulerAsync(trigger.Key)).Should().NotBeNull();
    }

    // The schema script creates qrtz_job_details first, then fails on the table that already exists. Its transaction
    // must roll that back, or the next run would take the incomplete schema for a complete one.
    [Fact]
    public async Task InterruptedSchemaScript_ShouldRollBackAndLeaveNoQuartzSchema()
    {
        await ExecuteAsync(ConnectionString, "CREATE TABLE qrtz_triggers (trigger_name TEXT)");

        var act = () => DatabaseInitializer.InitializeQuartzDatabaseAsync(ConnectionString, NullLogger.Instance);

        await act.Should().ThrowAsync<PostgresException>();
        (await QuartzSchemaExistsAsync()).Should().BeFalse();
    }

    [Fact]
    public async Task MissingUpgradedColumn_ShouldBeRefusedBySchemaValidation()
    {
        await DatabaseInitializer.InitializeQuartzDatabaseAsync(ConnectionString, NullLogger.Instance);
        await ExecuteAsync(ConnectionString, "ALTER TABLE qrtz_triggers DROP COLUMN misfire_threshold");

        var start = () => StartSchedulerAsync();

        (await start.Should().ThrowAsync<SchedulerException>())
            .Which.ToString().Should().Contain("add_trigger_misfire_threshold_postgres.sql");
    }

    // Starts a scheduler with the store settings of the Worker and schedules a job, so the trigger tables are written
    // with every column. Returns the scheduled trigger, or the one looked up by key when given.
    private static async Task<ITrigger> StartSchedulerAsync(TriggerKey? lookup = null)
    {
        await using var factory = QuartzSchedulerBuilder
            .Create(q => q
                .ConfigureScheduler(options => options.InstanceName = SchedulerName)
                .UsePersistentStore(store =>
                {
                    store.UsePostgres(ConnectionString);
                    store.UseSystemTextJsonSerializer();
                    store.UseClustering();
                    store.ConfigureStore(options => options.SchemaProvisioning = SchemaProvisioning.Validate);
                }))
            .Build();

        var scheduler = await factory.GetScheduler();
        try
        {
            await scheduler.Start();

            if (lookup is not null)
                return (await scheduler.GetTrigger(lookup))!;

            var job = JobBuilder.Create<NoOpJob>().WithIdentity($"job-{Guid.NewGuid():N}").Build();
            var trigger = TriggerBuilder.Create().ForJob(job).WithCronSchedule("0 0 3 * * ?").Build();
            await scheduler.ScheduleJob(job, trigger);
            (await scheduler.GetTrigger(trigger.Key)).Should().NotBeNull();

            return trigger;
        }
        finally
        {
            await scheduler.Shutdown(waitForJobsToComplete: false);
        }
    }

    private static async Task AssertColumnsExistAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        foreach (var (table, column) in UpgradedColumns)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT EXISTS (
                    SELECT 1 FROM information_schema.columns
                    WHERE table_schema = 'public' AND table_name = @table AND column_name = @column)
                """;
            command.Parameters.AddWithValue("table", table);
            command.Parameters.AddWithValue("column", column);

            (await command.ExecuteScalarAsync()).Should().Be(true, $"{table}.{column} should exist");
        }
    }

    private static async Task<bool> QuartzSchemaExistsAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT to_regclass('public.qrtz_job_details') IS NOT NULL";

        return (bool)(await command.ExecuteScalarAsync())!;
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private sealed class NoOpJob : IJob
    {
        public ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken) => ValueTask.CompletedTask;
    }
}
