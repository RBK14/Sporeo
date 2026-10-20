namespace Sporeo.Identity.Infrastructure.Profiles.Persistence;

/// <summary>
/// The database schema of the user profiles.
/// </summary>
internal static class ProfileSchema
{
    /// <summary>
    /// The schema name. It also holds the migrations history of <see cref="ProfileDbContext"/>, kept apart from
    /// the Identity one so the profiles can move to a database of their own.
    /// </summary>
    public const string Name = "profile";
}
