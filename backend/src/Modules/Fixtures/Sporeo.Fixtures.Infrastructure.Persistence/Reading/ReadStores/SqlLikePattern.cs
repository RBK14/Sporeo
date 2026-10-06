namespace Sporeo.Fixtures.Infrastructure.Persistence.Reading.ReadStores;

/// <summary>
/// Builds SQL Server <c>LIKE</c> patterns from user input. Use with <c>ESCAPE '\'</c>.
/// </summary>
internal static class SqlLikePattern
{
    public const string EscapeClause = @"ESCAPE '\'";

    public static string Contains(string value) => $"%{Escape(value)}%";

    private static string Escape(string value) =>
        value
            .Replace(@"\", @"\\")
            .Replace("%", @"\%")
            .Replace("_", @"\_")
            .Replace("[", @"\[");
}
