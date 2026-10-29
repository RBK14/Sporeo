using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Sporeo.Fixtures.Infrastructure.Persistence;

namespace Sporeo.Fixtures.Migrator;

/// <summary>
/// Initializes the Fixtures and Quartz databases before the API and the Worker start.
/// </summary>
public static partial class DatabaseInitializer
{
    private const string ScriptResourcePrefix = "Sporeo.Fixtures.Migrator.Scripts.";

    // The official Quartz.NET 4.6.0 schema, run only on a database without one.
    internal const string QuartzSchemaScript = "tables_sqlServer.sql";

    // The official required migrations from database/migrations/ of Quartz.NET, in release order, starting from
    // version 4.6.0: the schema script and every existing database are at 4.6.0, so only migrations of later releases
    // belong here. Each one checks before it alters, so the whole list runs on every start and is a no-op on an
    // up-to-date schema. The optional execution history scripts are left out: the Worker does not call
    // UseExecutionHistory, so Quartz never probes for those tables and columns.
    internal static readonly string[] QuartzUpgradeScripts = [];

    // The job of the former Fixtures outbox. Its type no longer exists, so a stored trigger would only end up in
    // the error state of Quartz.
    private const string RetiredOutboxJobName = "OutboxProcessorJob";
    private const string RetiredOutboxJobGroup = "Outbox";

    /// <summary>
    /// Applies Fixtures EF Core migrations, seeds the development catalog in Development and brings the Quartz schema
    /// up to the version the Worker runs.
    /// </summary>
    /// <param name="services">The root service provider.</param>
    /// <param name="logger">The logger used for initialization diagnostics.</param>
    /// <returns>A task that completes when both databases are initialized.</returns>
    public static async Task InitializeAsync(IServiceProvider services, ILogger logger)
    {
        try
        {
            logger.LogInformation("Starting Fixtures database migrations.");
            await services.InitializeDatabaseAsync();
            logger.LogInformation("Fixtures database migrations completed.");

            if (services.GetRequiredService<IHostEnvironment>().IsDevelopment())
            {
                await services.SeedDevelopmentDataAsync();
                logger.LogInformation("Fixtures development data seeded.");
            }
            else
            {
                logger.LogInformation("Skipping the Fixtures development seed outside Development.");
            }

            var configuration = services.GetRequiredService<IConfiguration>();
            var quartzConnectionString = configuration.GetConnectionString("quartz-db");
            if (string.IsNullOrWhiteSpace(quartzConnectionString))
            {
                throw new InvalidOperationException("Connection string 'quartz-db' was not found.");
            }

            await InitializeQuartzDatabaseAsync(quartzConnectionString, logger);
            logger.LogInformation("Database initialization completed successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while initializing the databases.");
            throw;
        }
    }

    /// <summary>
    /// Creates the Quartz schema on an empty database, applies the upgrade scripts and removes retired jobs.
    /// Safe to run on every start.
    /// </summary>
    /// <param name="connectionString">The connection string of the Quartz database.</param>
    /// <param name="logger">The logger used for initialization diagnostics.</param>
    internal static async Task InitializeQuartzDatabaseAsync(string connectionString, ILogger logger)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        if (await QuartzSchemaExistsAsync(connection))
        {
            logger.LogInformation("Quartz schema already exists; skipping schema script.");
        }
        else
        {
            logger.LogInformation("Quartz schema not found; applying schema script.");
            await ApplyScriptAsync(connection, QuartzSchemaScript);
            logger.LogInformation("Quartz schema script applied successfully.");
        }

        foreach (var upgradeScript in QuartzUpgradeScripts)
        {
            await ApplyScriptAsync(connection, upgradeScript);
            logger.LogInformation("Quartz upgrade script {Script} applied.", upgradeScript);
        }

        await RemoveRetiredOutboxJobAsync(connection, logger);
    }

    /// <summary>
    /// Reads an embedded script from the <c>Scripts</c> folder.
    /// </summary>
    /// <param name="scriptName">The file name of the script.</param>
    internal static async Task<string> ReadEmbeddedScriptAsync(string scriptName)
    {
        var resourceName = ScriptResourcePrefix + scriptName;
        var assembly = Assembly.GetExecutingAssembly();
        await using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{resourceName}' was not found.");

        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync();
    }

    // One transaction per script: DDL is transactional in SQL Server, so a script that fails part way leaves the
    // schema as it was. Without it, an interrupted schema script would leave QRTZ_JOB_DETAILS behind and the next
    // run would take the incomplete schema for an existing one.
    private static async Task ApplyScriptAsync(SqlConnection connection, string scriptName)
    {
        var script = await ReadEmbeddedScriptAsync(scriptName);

        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
        await ExecuteSqlBatchesAsync(connection, transaction, script);
        await transaction.CommitAsync();
    }

    private static async Task RemoveRetiredOutboxJobAsync(SqlConnection connection, ILogger logger)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;
            DELETE FROM [dbo].[QRTZ_FIRED_TRIGGERS] WHERE [JOB_NAME] = @JobName AND [JOB_GROUP] = @JobGroup;
            DELETE simple FROM [dbo].[QRTZ_SIMPLE_TRIGGERS] AS simple
                INNER JOIN [dbo].[QRTZ_TRIGGERS] AS trigger_row
                    ON trigger_row.[SCHED_NAME] = simple.[SCHED_NAME]
                    AND trigger_row.[TRIGGER_NAME] = simple.[TRIGGER_NAME]
                    AND trigger_row.[TRIGGER_GROUP] = simple.[TRIGGER_GROUP]
                WHERE trigger_row.[JOB_NAME] = @JobName AND trigger_row.[JOB_GROUP] = @JobGroup;
            DELETE FROM [dbo].[QRTZ_TRIGGERS] WHERE [JOB_NAME] = @JobName AND [JOB_GROUP] = @JobGroup;
            DELETE FROM [dbo].[QRTZ_JOB_DETAILS] WHERE [JOB_NAME] = @JobName AND [JOB_GROUP] = @JobGroup;
            SELECT @@ROWCOUNT;
            COMMIT TRANSACTION;
            """;
        command.Parameters.AddWithValue("@JobName", RetiredOutboxJobName);
        command.Parameters.AddWithValue("@JobGroup", RetiredOutboxJobGroup);

        var removedJobs = Convert.ToInt32(await command.ExecuteScalarAsync());
        if (removedJobs > 0)
            logger.LogInformation("Removed the retired Quartz job {JobGroup}.{JobName}.", RetiredOutboxJobGroup, RetiredOutboxJobName);
    }

    private static async Task<bool> QuartzSchemaExistsAsync(SqlConnection connection)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT CASE
                WHEN OBJECT_ID(N'[dbo].[QRTZ_JOB_DETAILS]', N'U') IS NULL THEN 0
                ELSE 1
            END
            """;

        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result) == 1;
    }

    private static async Task ExecuteSqlBatchesAsync(SqlConnection connection, SqlTransaction transaction, string script)
    {
        foreach (var batch in SplitSqlBatches(script))
        {
            // Skip USE statements — the connection already targets quartz-db. The official scripts name a
            // placeholder database and put comments before the statement, so they are stripped before matching.
            if (UseStatementRegex().IsMatch(CommentLineRegex().Replace(batch, string.Empty).Trim()))
            {
                continue;
            }

            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = batch;
            await command.ExecuteNonQueryAsync();
        }
    }

    private static IEnumerable<string> SplitSqlBatches(string script)
    {
        return GoBatchRegex().Split(script)
            .Select(batch => batch.Trim())
            .Where(batch => batch.Length > 0);
    }

    [GeneratedRegex(@"^\s*GO\s*$", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    private static partial Regex GoBatchRegex();

    [GeneratedRegex(@"^\s*--.*$", RegexOptions.Multiline)]
    private static partial Regex CommentLineRegex();

    [GeneratedRegex(@"^USE\s+\[.+\]\s*;?\s*$", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex UseStatementRegex();
}
