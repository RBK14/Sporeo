// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Reflection;
using Npgsql;
using Sporeo.BuildingBlocks.Infrastructure;
using Sporeo.Fixtures.Infrastructure.Persistence;

namespace Sporeo.Fixtures.Migrator;

/// <summary>
/// Initializes the Fixtures and Quartz databases before the API and the Worker start.
/// </summary>
public static class DatabaseInitializer
{
    private const string ScriptResourcePrefix = "Sporeo.Fixtures.Migrator.Scripts.";

    // The official Quartz.NET 4.6.0 schema (database/tables/tables_postgres.sql), run only on a database without one.
    // The script's opening DO block, which drops every qrtz_ table first, is removed: it would wipe the scheduler
    // state if the script ever ran on a database that already has tables.
    internal const string QuartzSchemaScript = "tables_postgres.sql";

    // The official required migrations from database/migrations/ of Quartz.NET, in release order, starting from
    // version 4.6.0: the schema script and every existing database are at 4.6.0, so only migrations of later releases
    // belong here. Each one checks before it alters, so the whole list runs on every start and is a no-op on an
    // up-to-date schema. The optional execution history scripts are left out: the Worker does not call
    // UseExecutionHistory, so Quartz never probes for those tables and columns.
    internal static readonly string[] QuartzUpgradeScripts = [];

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
            var quartzConnectionString = configuration.GetRequiredConnectionString("quartz-db");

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
    /// Creates the Quartz schema on an empty database and applies the upgrade scripts.
    /// Safe to run on every start.
    /// </summary>
    /// <param name="connectionString">The connection string of the Quartz database.</param>
    /// <param name="logger">The logger used for initialization diagnostics.</param>
    internal static async Task InitializeQuartzDatabaseAsync(string connectionString, ILogger logger)
    {
        await using var connection = new NpgsqlConnection(connectionString);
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

    // One transaction per script: DDL is transactional in PostgreSQL, so a script that fails part way leaves the
    // schema as it was. Without it, an interrupted schema script would leave qrtz_job_details behind and the next
    // run would take the incomplete schema for an existing one. Npgsql sends the whole script as one command, so it
    // needs no splitting into batches.
    private static async Task ApplyScriptAsync(NpgsqlConnection connection, string scriptName)
    {
        var script = await ReadEmbeddedScriptAsync(scriptName);

        await using var transaction = await connection.BeginTransactionAsync();
        await using (var command = new NpgsqlCommand(script, connection, transaction))
        {
            await command.ExecuteNonQueryAsync();
        }

        await transaction.CommitAsync();
    }

    private static async Task<bool> QuartzSchemaExistsAsync(NpgsqlConnection connection)
    {
        await using var command = new NpgsqlCommand("SELECT to_regclass('public.qrtz_job_details') IS NOT NULL", connection);

        return (bool)(await command.ExecuteScalarAsync())!;
    }
}
