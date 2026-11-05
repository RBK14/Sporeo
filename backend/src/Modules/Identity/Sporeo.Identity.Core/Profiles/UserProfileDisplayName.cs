namespace Sporeo.Identity.Core.Profiles;

/// <summary>
/// Limits of the display name and the normalization that brings a name from outside the profile use cases, such as
/// the registration event, within those limits, so a profile is always created and the user can change the name later.
/// </summary>
/// <remarks>
/// Sign-up checks the same display name limits in <see cref="Accounts.AccountRules"/> on purpose, as it validates the
/// name it hands to the profile. The profile keeps its own copy, so it can move to a users service without taking the
/// account rules along.
/// </remarks>
public static class UserProfileDisplayName
{
    /// <summary>
    /// The shortest accepted display name, counted after trimming.
    /// </summary>
    public const int MinLength = 2;

    /// <summary>
    /// The longest accepted display name, counted after trimming.
    /// </summary>
    public const int MaxLength = 50;

    /// <summary>
    /// The start of the name given to a profile whose display name is missing or too short. It is followed by the
    /// first four hexadecimal digits of the account identifier, so such names differ from one another.
    /// </summary>
    public const string FallbackPrefix = "User-";

    /// <summary>
    /// Trims the display name, shortens one that is too long and replaces one that is missing or too short.
    /// </summary>
    /// <param name="displayName">The display name to normalize; may break the rules or be missing.</param>
    /// <param name="userId">The identifier of the account, used for the fallback name.</param>
    /// <returns>A display name between <see cref="MinLength"/> and <see cref="MaxLength"/> characters long.</returns>
    public static string Normalize(string? displayName, Guid userId)
    {
        var normalized = displayName?.Trim() ?? string.Empty;

        if (normalized.Length > MaxLength)
        {
            // Cutting between the halves of a surrogate pair would leave an invalid character at the end.
            var length = char.IsHighSurrogate(normalized[MaxLength - 1])
                ? MaxLength - 1
                : MaxLength;

            normalized = normalized[..length].TrimEnd();
        }

        return normalized.Length < MinLength
            ? $"{FallbackPrefix}{userId.ToString("N")[..4]}"
            : normalized;
    }
}
