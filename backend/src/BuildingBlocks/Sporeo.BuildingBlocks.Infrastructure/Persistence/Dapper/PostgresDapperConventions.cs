using Dapper;

namespace Sporeo.BuildingBlocks.Infrastructure.Persistence.Dapper;

/// <summary>
/// The Dapper settings of a read side over a PostgreSQL database configured with <c>UsePostgres</c>.
/// </summary>
public static class PostgresDapperConventions
{
    /// <summary>
    /// Maps the snake_case columns to PascalCase members (<c>created_at</c> to <c>CreatedAt</c>) and registers
    /// <see cref="UtcDateTimeOffsetTypeHandler"/>. Safe to call more than once.
    /// </summary>
    /// <remarks>
    /// The settings are process-wide, and Dapper caches the mapping of each query the first time it runs, so call it
    /// once at startup, before the first query, for example from the module registration of the read stores.
    /// Matching the names lets a query select <c>created_at</c> instead of aliasing every column
    /// (<c>created_at AS "CreatedAt"</c>). The typed identifier handlers are registered on their own, with
    /// <see cref="TypedIdTypeHandlerRegistration"/>.
    /// </remarks>
    public static void Register()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
        UtcDateTimeOffsetTypeHandlerRegistration.Register();
    }
}
