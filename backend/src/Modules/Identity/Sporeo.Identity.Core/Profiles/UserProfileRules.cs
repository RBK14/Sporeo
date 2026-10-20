namespace Sporeo.Identity.Core.Profiles;

/// <summary>
/// Limits of the profile data that the use cases validate before the profile store sees it.
/// </summary>
/// <remarks>
/// Sign-up checks the same display name limits in <see cref="Accounts.AccountRules"/>. The profile keeps its own copy,
/// so it can move to a separate service without taking the account rules along.
/// </remarks>
public static class UserProfileRules
{
    /// <summary>
    /// The shortest accepted display name, counted after trimming.
    /// </summary>
    public const int DisplayNameMinLength = 2;

    /// <summary>
    /// The longest accepted display name, counted after trimming.
    /// </summary>
    public const int DisplayNameMaxLength = 50;
}
