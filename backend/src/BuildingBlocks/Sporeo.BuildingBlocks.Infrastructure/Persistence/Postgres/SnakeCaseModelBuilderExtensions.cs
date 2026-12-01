// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Globalization;
using EFCore.NamingConventions.Internal;
using Microsoft.EntityFrameworkCore;

namespace Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;

/// <summary>
/// Completes the snake_case naming of <see cref="PostgresDbContextOptionsBuilderExtensions.UsePostgres"/> for the
/// names a library maps explicitly.
/// </summary>
public static class SnakeCaseModelBuilderExtensions
{
    /// <summary>
    /// Rewrites in snake_case the table and index names that are still in PascalCase after the model has been built,
    /// for example <c>AspNetUsers</c> to <c>asp_net_users</c> and <c>EmailIndex</c> to <c>email_index</c>.
    /// Call it last in <c>OnModelCreating</c>, after the libraries have mapped their entities.
    /// </summary>
    /// <remarks>
    /// The naming convention renames only the names EF Core derives itself. ASP.NET Core Identity and OpenIddict name
    /// their tables and some indexes explicitly (<c>ToTable("AspNetUsers")</c>), and an explicit name always wins over
    /// a convention, so without this step those tables would keep PascalCase next to snake_case columns. The names are
    /// rewritten with the rewriter of the convention itself, so they follow exactly the same rules; names already in
    /// snake_case are left as they are. The rewriter lives in the internal namespace of EFCore.NamingConventions, so an
    /// upgrade of that package must be checked against the migrations (<c>has-pending-model-changes</c>).
    /// </remarks>
    /// <param name="modelBuilder">The model builder of the context.</param>
    /// <returns>The same <paramref name="modelBuilder"/> instance for chaining.</returns>
    public static ModelBuilder UseSnakeCaseForExplicitNames(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        var rewriter = new SnakeCaseNameRewriter(CultureInfo.InvariantCulture);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            // A derived type shares the table of its root, which is renamed once, there.
            var tableName = entityType.GetTableName();
            if (entityType.BaseType is null && tableName is not null && HasUpperCase(tableName))
            {
                entityType.SetTableName(rewriter.RewriteName(tableName));
            }

            foreach (var index in entityType.GetDeclaredIndexes())
            {
                var indexName = index.GetDatabaseName();
                if (indexName is not null && HasUpperCase(indexName))
                {
                    index.SetDatabaseName(rewriter.RewriteName(indexName));
                }
            }
        }

        return modelBuilder;
    }

    private static bool HasUpperCase(string name) => name.Any(char.IsUpper);
}
