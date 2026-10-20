using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Sporeo.Identity.Infrastructure.Common;

/// <summary>
/// Recognizes SQL Server errors that the stores report as expected outcomes rather than failures.
/// </summary>
internal static class SqlServerErrors
{
    private const int DuplicateKeyInUniqueIndex = 2601;
    private const int UniqueConstraintViolation = 2627;

    /// <summary>
    /// Returns whether the save failed because a row with the same unique key already exists.
    /// </summary>
    public static bool IsUniqueKeyViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: DuplicateKeyInUniqueIndex or UniqueConstraintViolation };
}
