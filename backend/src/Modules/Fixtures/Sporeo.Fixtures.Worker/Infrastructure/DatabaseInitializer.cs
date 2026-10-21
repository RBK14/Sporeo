using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Sporeo.Fixtures.Infrastructure.Persistence;

namespace Sporeo.Fixtures.Worker.Infrastructure;

/// <summary>
/// Initializes Fixtures and Quartz databases for the Worker process.
/// </summary>
public static partial class DatabaseInitializer
{
    private const string QuartzSchemaScriptResourceName = "Sporeo.Fixtures.Worker.Scripts.quartz_schema.sql";

    // The job of the former Fixtures outbox. Its type no longer exists, so a stored trigger would only end up in
    // the error state of Quartz.
    private const string RetiredOutboxJobName = "OutboxProcessorJob";
    private const string RetiredOutboxJobGroup = "Outbox";

    /// <summary>
    /// Applies Fixtures EF Core migrations and ensures the Quartz schema exists.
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

            await InitializeQuartzDatabaseAsync(services, logger);
            logger.LogInformation("Database initialization completed successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while initializing the databases.");
            throw;
        }
    }

    private static async Task InitializeQuartzDatabaseAsync(IServiceProvider services, ILogger logger)
    {
        var configuration = services.GetRequiredService<IConfiguration>();
        var connectionString = configuration.GetConnectionString("quartz-db");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'quartz-db' was not found.");
        }

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        if (await QuartzSchemaExistsAsync(connection))
        {
            logger.LogInformation("Quartz schema already exists; skipping schema script.");
            await RemoveRetiredOutboxJobAsync(connection, logger);
            return;
        }

        logger.LogInformation("Quartz schema not found; applying schema script.");
        var script = await ReadEmbeddedQuartzSchemaScriptAsync();
        await ExecuteSqlBatchesAsync(connection, script);
        logger.LogInformation("Quartz schema script applied successfully.");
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

    private static async Task<string> ReadEmbeddedQuartzSchemaScriptAsync()
    {
        var assembly = Assembly.GetExecutingAssembly();
        await using var stream = assembly.GetManifestResourceStream(QuartzSchemaScriptResourceName)
            ?? throw new InvalidOperationException(
                $"Embedded resource '{QuartzSchemaScriptResourceName}' was not found.");

        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync();
    }

    private static async Task ExecuteSqlBatchesAsync(SqlConnection connection, string script)
    {
        foreach (var batch in SplitSqlBatches(script))
        {
            if (string.IsNullOrWhiteSpace(batch))
            {
                continue;
            }

            // Skip USE statements — the connection already targets quartz-db.
            if (UseStatementRegex().IsMatch(batch.Trim()))
            {
                continue;
            }

            await using var command = connection.CreateCommand();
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

    [GeneratedRegex(@"^USE\s+\[.+\]\s*;?\s*$", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex UseStatementRegex();
}
