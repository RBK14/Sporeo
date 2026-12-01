// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Infrastructure.Persistence.Reading.ReadStores;

/// <summary>
/// Builds PostgreSQL <c>LIKE</c> / <c>ILIKE</c> patterns from user input. Use with <c>ESCAPE '\'</c>.
/// </summary>
/// <remarks>
/// Escapes the backslash and the <c>%</c> and <c>_</c> wildcards. Unlike in SQL Server, <c>[</c> is not special.
/// </remarks>
internal static class SqlLikePattern
{
    public const string EscapeClause = @"ESCAPE '\'";

    public static string Contains(string value) => $"%{Escape(value)}%";

    private static string Escape(string value) =>
        value
            .Replace(@"\", @"\\")
            .Replace("%", @"\%")
            .Replace("_", @"\_");
}
