using Microsoft.Data.SqlClient;

namespace Sporeo.Testing.SqlServer;

/// <summary>
/// Gives tests their own SQL Server databases. Uses the server from <see cref="ServerVariable"/> when it is set,
/// e.g. a container in CI, and LocalDB otherwise, which is available on Windows only.
/// </summary>
public static class SqlServerTestDatabase
{
    /// <summary>
    /// Environment variable with the connection string of the test server, without a database.
    /// </summary>
    public const string ServerVariable = "SPOREO_TEST_SQLSERVER";

    private const string LocalDbServer =
        "Server=(localdb)\\mssqllocaldb;Trusted_Connection=True;TrustServerCertificate=True;";

    /// <summary>
    /// Creates the connection string of a database on the test server.
    /// </summary>
    /// <param name="databaseName">The database name, unique per test class so test projects running in parallel do not collide.</param>
    public static string CreateConnectionString(string databaseName) =>
        new SqlConnectionStringBuilder(ServerConnectionString) { InitialCatalog = databaseName }.ConnectionString;

    /// <summary>
    /// Fails with a clear message when the test server cannot be reached.
    /// </summary>
    public static async Task EnsureAvailableAsync()
    {
        try
        {
            await using var connection = new SqlConnection(CreateConnectionString("master"));
            await connection.OpenAsync();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"A SQL Server is required for these tests: LocalDB on Windows, or any server whose connection string " +
                $"(without a database) is set in the {ServerVariable} environment variable.", ex);
        }
    }

    /// <summary>
    /// Drops the database if it exists, so the test starts from an empty server.
    /// </summary>
    public static async Task RecreateDatabaseAsync(string databaseName)
    {
        await using var connection = new SqlConnection(CreateConnectionString("master"));
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            IF DB_ID(N'{databaseName}') IS NOT NULL
            BEGIN
                ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                DROP DATABASE [{databaseName}];
            END
            """;
        await command.ExecuteNonQueryAsync();
    }

    private static string ServerConnectionString =>
        Environment.GetEnvironmentVariable(ServerVariable) is { Length: > 0 } server ? server : LocalDbServer;
}
