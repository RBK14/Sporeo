// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Npgsql;

namespace Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;

/// <summary>
/// Recognizes PostgreSQL errors that stores report as expected outcomes rather than failures.
/// </summary>
public static class PostgresErrors
{
    /// <summary>
    /// Returns whether the statement failed because a row with the same unique key already exists, whether the key is
    /// the primary key, a unique constraint or a unique index.
    /// </summary>
    /// <remarks>
    /// The whole chain of inner exceptions is searched, because the <see cref="PostgresException"/> is wrapped
    /// differently on each path: directly by <c>DbUpdateException</c> from <c>SaveChanges</c>, not at all by Dapper,
    /// and deeper still when the retrying execution strategy or a consumer wraps it again.
    /// PostgreSQL aborts the whole transaction on the violation. Inside an explicit transaction the caller can only
    /// report the outcome and roll back; any further statement fails until then.
    /// </remarks>
    /// <param name="exception">The exception thrown by the store, for example a <c>DbUpdateException</c>.</param>
    /// <returns><see langword="true"/> when the error is <c>23505</c> (unique_violation).</returns>
    public static bool IsUniqueKeyViolation(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                return true;
            }
        }

        return false;
    }
}
