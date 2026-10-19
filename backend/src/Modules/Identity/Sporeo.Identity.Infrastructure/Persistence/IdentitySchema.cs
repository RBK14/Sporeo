namespace Sporeo.Identity.Infrastructure.Persistence;

/// <summary>
/// The database schema of the Identity accounts and tokens.
/// </summary>
internal static class IdentitySchema
{
    /// <summary>
    /// The schema name. It also holds the migrations history, so other contexts in the same database
    /// keep a migrations history of their own.
    /// </summary>
    public const string Name = "identity";
}
