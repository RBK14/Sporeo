namespace Sporeo.Identity.Core.Profiles;

/// <summary>
/// Brings a display name that arrives from outside the profile use cases, such as the registration event, within
/// <see cref="UserProfileRules"/>, so a profile is always created and the user can change the name later.
/// </summary>
public static class UserProfileDisplayName
{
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
    /// <returns>A display name that satisfies <see cref="UserProfileRules"/>.</returns>
    public static string Normalize(string? displayName, Guid userId)
    {
        var normalized = displayName?.Trim() ?? string.Empty;

        if (normalized.Length > UserProfileRules.DisplayNameMaxLength)
        {
            // Cutting between the halves of a surrogate pair would leave an invalid character at the end.
            var length = char.IsHighSurrogate(normalized[UserProfileRules.DisplayNameMaxLength - 1])
                ? UserProfileRules.DisplayNameMaxLength - 1
                : UserProfileRules.DisplayNameMaxLength;

            normalized = normalized[..length].TrimEnd();
        }

        return normalized.Length < UserProfileRules.DisplayNameMinLength
            ? $"{FallbackPrefix}{userId.ToString("N")[..4]}"
            : normalized;
    }
}
