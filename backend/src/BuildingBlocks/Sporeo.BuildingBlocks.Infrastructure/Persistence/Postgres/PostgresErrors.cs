using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;

/// <summary>
/// Recognizes PostgreSQL errors that stores report as expected outcomes rather than failures.
/// </summary>
public static class PostgresErrors
{
    /// <summary>
    /// Returns whether the save failed because a row with the same unique key already exists, whether the key is the
    /// primary key, a unique constraint or a unique index.
    /// </summary>
    /// <remarks>
    /// PostgreSQL aborts the whole transaction on the violation. Inside an explicit transaction the caller can only
    /// report the outcome and roll back; any further statement fails until then.
    /// </remarks>
    /// <param name="exception">The exception thrown by <c>SaveChanges</c>.</param>
    /// <returns><see langword="true"/> when the error is <c>23505</c> (unique_violation).</returns>
    public static bool IsUniqueKeyViolation(DbUpdateException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
    }
}
