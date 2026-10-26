using FluentAssertions;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;
using Quartz;
using Sporeo.Fixtures.Worker.Infrastructure;
using Sporeo.Testing.SqlServer;

namespace Sporeo.Fixtures.Worker.Tests.Infrastructure;

/// <summary>
/// Runs the Quartz part of the migration task against SQL Server, then starts a real scheduler with the production
/// store settings, whose schema validation refuses a database the migration did not bring up to date.
/// </summary>
[Collection(WorkerSqlServerCollection.Name)]
public sealed class QuartzSchemaInitializerSqlServerTests : IAsyncLifetime
{
    private const string DatabaseName = "Sporeo_Fixtures_Quartz_Schema_Tests";
    // The SCHED_NAME of the stored rows; each scheduler is shut down before the next one starts with the same name.
    private const string SchedulerName = "quartz-schema-tests";

    // The columns Quartz.NET 4.2 to 4.6 added, which 4.6 probes at startup.
    private static readonly (string Table, string Column)[] UpgradedColumns =
    [
        ("QRTZ_TRIGGERS", "CONTINUES_TRIGGER_NAME"),
        ("QRTZ_TRIGGERS", "CONTINUES_TRIGGER_GROUP"),
        ("QRTZ_TRIGGERS", "CONTINUATION_CONDITION"),
        ("QRTZ_TRIGGERS", "OVERLAP_POLICY"),
        ("QRTZ_TRIGGERS", "PAUSE_REASON"),
        ("QRTZ_TRIGGERS", "PAUSED_BY"),
        ("QRTZ_TRIGGERS", "PAUSED_AT"),
        ("QRTZ_TRIGGERS", "MISFIRE_THRESHOLD"),
        ("QRTZ_FIRED_TRIGGERS", "PROGRESS"),
        ("QRTZ_FIRED_TRIGGERS", "PROGRESS_MESSAGE"),
        ("QRTZ_FIRED_TRIGGERS", "INTERRUPT_REQUESTED_TIME"),
        ("QRTZ_PAUSED_TRIGGER_GRPS", "PAUSE_REASON"),
        ("QRTZ_PAUSED_TRIGGER_GRPS", "PAUSED_BY"),
        ("QRTZ_PAUSED_TRIGGER_GRPS", "PAUSED_AT"),
        ("QRTZ_PAUSED_JOB_GRPS", "PAUSE_REASON"),
        ("QRTZ_PAUSED_JOB_GRPS", "PAUSED_BY"),
        ("QRTZ_PAUSED_JOB_GRPS", "PAUSED_AT"),
        ("QRTZ_SCHEDULER_STATE", "QUARTZ_VERSION"),
    ];

    private static readonly string ConnectionString = SqlServerTestDatabase.CreateConnectionString(DatabaseName);

    public async Task InitializeAsync()
    {
        await SqlServerTestDatabase.EnsureAvailableAsync();
        await SqlServerTestDatabase.RecreateDatabaseAsync(DatabaseName);
        await ExecuteAsync(SqlServerTestDatabase.CreateConnectionString("master"), $"CREATE DATABASE [{DatabaseName}]");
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

    [Fact]
    public async Task MissingUpgradedColumn_ShouldBeRefusedBySchemaValidation()
    {
        await DatabaseInitializer.InitializeQuartzDatabaseAsync(ConnectionString, NullLogger.Instance);
        await ExecuteAsync(ConnectionString, "ALTER TABLE [dbo].[QRTZ_TRIGGERS] DROP COLUMN [MISFIRE_THRESHOLD]");

        var start = () => StartSchedulerAsync();

        (await start.Should().ThrowAsync<SchedulerException>())
            .Which.ToString().Should().Contain("add_trigger_misfire_threshold_sqlServer.sql");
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
                    store.UseSqlServer(ConnectionString);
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
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();

        foreach (var (table, column) in UpgradedColumns)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT COL_LENGTH(@Table, @Column)";
            command.Parameters.AddWithValue("@Table", table);
            command.Parameters.AddWithValue("@Column", column);

            (await command.ExecuteScalarAsync()).Should().NotBe(DBNull.Value, $"{table}.{column} should exist");
        }
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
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
